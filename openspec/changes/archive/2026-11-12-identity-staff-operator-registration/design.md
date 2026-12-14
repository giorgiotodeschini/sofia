# Design

## Context

The repository currently contains only documentation and the OpenSpec workspace: there is no `src/` tree, no database, and no existing specs (see proposal.md - Impact). This change creates the first module, so it also establishes the layout that the other three bounded contexts will copy:

- Modular monolith: a host project (`src/Sofia.Api/`) composes modules under `src/Modules/`. Modules communicate only through public contracts, never through another module's Domain or Infrastructure code.
- Vertical slices: each use case lives under `Features/<UseCase>/` with its command, validator, handler, and endpoint together.
- Persistence: PostgreSQL, with the module's tables isolated in the `staff` schema.
- Specs under `specs/identity-staff/*` define the externally observable behavior that this design must satisfy.

## Goals / Non-Goals

**Goals:**
- Deliver every requirement in the four delta specs, using ASP.NET Core Identity as the authority for credentials, lockout, two-factor authentication, and sign-in.
- Keep domain invariants (fiscal code and VAT format, activation state, invitation lifetime, qualification uniqueness) in domain types, enforced regardless of which endpoint calls them.
- Provide a public query contract so ShiftManagement can ask "is operator O qualified for service S" without reaching into this module.

**Non-Goals:**
- Email delivery through a real provider. Invitation delivery is behind an abstraction; this change ships a non-production implementation only.
- Operator self-service profile editing, password reset, account deactivation, and operator availability (ShiftManagement).
- Audit log persistence. Qualification records keep the granting and revoking identifiers, but the append-only audit trail belongs to AuditAndOverrides.
- Checksum validation of the Codice Fiscale control character and the Partita IVA check digit (see Decisions).

## Decisions

### D1 - Identity integration: `ApplicationUser` is the aggregate root for operator accounts
`ApplicationUser : IdentityUser<Guid>` carries the personal data (`FirstName`, `LastName`, `FiscalCode`, `VatNumber`) and the activation state. Domain behavior is expressed as methods on this type (`RegisterAsPending`, `Activate`), and the value objects `FiscalCode`, `VatNumber`, and `PersonName` validate their own input at construction.

- *Alternative considered:* a separate domain `Operator` aggregate mapped onto the Identity user table. Rejected for this change: it duplicates every field, adds a mapping layer between two models that always change together, and the Identity user already is the account lifecycle. The explicit mapping extension classes still exist, but they map between the Identity entity, domain value objects, and response DTOs.
- `OperatorId` wraps the user's `Guid` at the module boundary. Identity requires `Guid` keys, so the wrapper is applied in endpoints and contracts, not inside `IdentityUser`.

### D2 - Activation reuses Identity's email-confirmation gate instead of a custom flag
New accounts are created with `EmailConfirmed = false` and no password. Activation sets the password and then sets `EmailConfirmed = true`. Sign-in is configured with `RequireConfirmedEmail = true`, so a pending account fails the sign-in check in the same way as a wrong password, which satisfies the generic-error requirement without a second state flag. Email verification mail is never sent because the invitation is the verification.

- *Trade-off:* the email-confirmed flag is now overloaded to mean "activated". This is documented in the module code and is acceptable because the module never allows an unactivated account to confirm its email by any other path.

### D3 - Invitation tokens: random, hashed at rest, single use, conditionally consumed
- Token: 32 bytes from `RandomNumberGenerator`, encoded as base64url. Stored as a SHA-256 hash in `staff.OperatorInvitations` together with `ExpiresAt`, `ConsumedAt`, and `InvalidatedAt`. A SHA-256 hash (not a password hash) is appropriate because the token itself has 256 bits of entropy.
- Lifetime: `Invitations:Lifetime` option, default 48 hours. An `IValidateOptions` implementation rejects zero, negative, or values above 48 hours at startup, which satisfies the configuration-error scenario.
- Re-issuing marks earlier unconsumed invitations for the same operator as invalidated, in the same transaction as the new insert.
- Consumption is a conditional update (`UPDATE ... SET consumed_at = now WHERE token_hash = @h AND consumed_at IS NULL AND invalidated_at IS NULL AND expires_at > now`). Zero affected rows yields the single generic invalid-invitation error. This closes the race where two concurrent activations use the same token.
- Delivery: an `IInvitationDelivery` port receives the operator's email and the activation link. The only implementation in this change writes the link to the application log in Development and is not registered in other environments. This keeps the port without committing to an email provider.

### D4 - Password policy and lockout are Identity options plus one custom validator
- `PasswordOptions`: `RequiredLength = 12`, `RequireDigit`, `RequireLowercase`, `RequireUppercase`, `RequireNonAlphanumeric`, and `RequiredUniqueChars = 1`.
- Maximum length of 128 and the email-containment rule are not provided by Identity. They are enforced by one custom `IPasswordValidator<ApplicationUser>` and by the FluentValidation request validator for the activation endpoint, so both paths agree.
- Lockout: `Lockout.MaxFailedAccessAttempts = 5`, `DefaultLockoutTimeSpan = 15 minutes`, `AllowedForNewUsers = true`. These are assumed values (see Open Questions).

### D5 - Sessions are Identity cookies, and 2FA uses Identity's authenticator-app flow
- Sign-in establishes the ASP.NET Core Identity application cookie (`HttpOnly`, `Secure`, `SameSite=Strict`). Bearer tokens are not issued in this change.
- Rationale: a cookie session is server-revocable and keeps the password-based flow simple. The Angular client is expected to be served behind the same origin as the API, so `SameSite=Strict` cookies are sent.
- Two-factor authentication uses Identity's TOTP authenticator flow (`GetAuthenticatorKeyAsync`, `VerifyTwoFactorTokenAsync`, `SetTwoFactorEnabledAsync`). It is opt-in per account, matching the spec. Recovery codes are not in the spec and are not included.

### D6 - Roles: one `HealthDirector` role, with "Administrator" as its name in the domain
The request lists `HealthDirector / Administrator`. The domain documents (config.yaml, README) use "Health Direction (administrator)" for the same authority, so this design defines a single role, `HealthDirector`. No second role is created. The `HealthDirector` role cannot be granted by registration or activation. **Decided by the project owner:** it is seeded once at startup from `Bootstrap:HealthDirectorEmail` when no `HealthDirector` exists, and that account is then activated through the normal invitation flow.

Authorization is a named policy, `HealthDirectorOnly`, that requires the `HealthDirector` role. Endpoint groups for service and qualification management call `.RequireAuthorization("HealthDirectorOnly")`.

### D7 - Mediator and mapping
- Dispatch uses `martinothamar/Mediator` (MIT, source-generated, MediatR-style API). It was chosen from Context7 results: it is open source, avoids reflection at runtime, and has the MediatR API the team already knows. Alternatives considered: `ZeroAlloc.Mediator` (lower reputation score), `Foundatio.Mediator` (convention-heavy), `Wolverine` (message bus with broader scope than this slice needs). Exact API signatures are to be verified against Context7 during apply, as the project config requires.
- Validation runs in a Mediator pipeline behavior that executes the FluentValidation validator for the request type before the handler. Handlers therefore receive only validated commands.
- Mapping uses static extension classes per slice (for example `OperatorMappings.ToResponse(this ApplicationUser user)`). No AutoMapper.
- Endpoints are classes implementing a small `IEndpoint` interface with `MapEndpoint(IEndpointRouteBuilder)`. The module's registration method discovers them by assembly scan.

### D8 - Persistence and concurrency
- One `StaffDbContext` with `HasDefaultSchema("staff")`. Identity tables are created in `staff` by the module's EF Core migrations history (`staff.__EFMigrationsHistory`).
- Unique indexes: `FiscalCode`, `VatNumber`, and the Identity normalized email index. A unique-constraint violation (PostgreSQL `23505`) is translated to the conflict error, so concurrent duplicate registrations cannot both succeed.
- Qualifications: partial unique index on `(OperatorId, ServiceId) WHERE RevokedAt IS NULL`. This allows a qualification to be granted again after revocation while keeping the history row.
- Services: unique index on `lower(Name)`.
- Time comes from an injected `TimeProvider`, so expiry and lockout behavior can be tested deterministically.

### D9 - Validation rules for identity attributes
- Fiscal Code: 16 characters, normalized to uppercase, matching the Codice Fiscale layout `^[A-Z]{6}[0-9LMNPQRSTUV]{2}[ABCDEHLMPRST][0-9LMNPQRSTUV]{2}[A-Z][0-9LMNPQRSTUV]{3}[A-Z]$`. The layout accepts omocodia substitutions.
- VAT Number: exactly 11 digits.
- Neither the control character of the Fiscal Code nor the check digit of the VAT Number is verified. Format validation is deterministic and matches the spec; checksum verification would reject some legitimate values if the algorithm were wrong, so it is deferred.

### D10 - Service ownership inside this change
**Decided by the project owner:** `IdentityAndStaff` owns the `Service` entity, as the request states, because qualifications need a referenced service. The project config assigns service configuration (hours, rest rules, day/night type) to ShiftManagement. This change therefore creates only a reference record (`ServiceId`, unique `Name`). ShiftManagement will reference it by id and add its own scheduling configuration in a later change.

## Risks / Trade-offs

- **[Cookie sessions and CSRF]** A cookie session makes state-changing endpoints vulnerable to cross-site requests if the cookie is sent cross-site. → `SameSite=Strict`, `HttpOnly`, `Secure`, same-origin deployment, and anti-forgery validation on all unsafe-method endpoints.
- **[Token exposure in logs]** The Development invitation delivery logs the activation link, which is a credential. → Registered only in Development, and logged at a level that the production configuration does not enable. The production delivery provider is a follow-up.
- **[Overloaded email-confirmed flag]** See D2. → Only the activation path sets it; covered by a scenario test that a pending account cannot sign in.
- **[Duplicate-registration race]** Two requests could pass a read-then-insert check. → Unique indexes plus translation of `23505` to conflict (D8).
- **[Account enumeration]** Different responses for "unknown email" and "wrong password" would reveal accounts. → Generic invalid-credentials response for sign-in and generic invalid-invitation response for activation (specs).
- **[Lockout denial of service]** An attacker can lock out a known operator by repeated failures. → Lockout is time-bounded (15 minutes) and the Health Direction can reset it through a later change; accepted for this slice.
- **[Password hashing cost]** Identity's default PBKDF2 iteration count adds latency to sign-in. → Accepted; it is the Identity default and is the security baseline.
- **[Checksum gaps]** Fiscal code and VAT check digits are not verified (D9). → Malformed-but-well-formed values can be stored. Acceptable at this slice; a later change can add checksum validation without a schema change.

## Migration Plan

Greenfield: there is no existing data to migrate.

1. Create the `staff` schema and the module's initial EF Core migration (Identity tables, operator attributes, invitations, services, qualifications, indexes).
2. Run the bootstrap seeding for the first `HealthDirector` when `Bootstrap:HealthDirectorEmail` is set and no `HealthDirector` exists.
3. Rollback: drop the `staff` schema. No other module depends on it yet.

## Open Questions

- **Lockout values (D4):** The 5-attempt / 15-minute values are assumptions. Confirm or replace them. Configuration-only; no change to the specs or tasks.
- **Invitation default lifetime (D3):** The default is assumed to be the 48-hour maximum. Confirm, or choose a shorter default. Configuration-only.
