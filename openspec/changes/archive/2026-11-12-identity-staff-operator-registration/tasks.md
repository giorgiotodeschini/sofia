# Tasks

Conventions for every group: the test project is `tests/Modules/IdentityAndStaff.Tests` (unit) and `tests/Modules/IdentityAndStaff.IntegrationTests` (PostgreSQL via Testcontainers). Each library API used must be checked against Context7 before it is written (config.yaml rule). Each task's verification is a command or test that must pass.

## 1. Solution scaffolding

- [x] 1.1 Create the solution with `src/Sofia.Api/`, `src/Modules/IdentityAndStaff/` (folders `Domain/`, `Features/`, `Infrastructure/`, `Contracts/`), and the two test projects; verify `dotnet build` succeeds with no warnings.
- [x] 1.2 Add package references (`Microsoft.AspNetCore.Identity.EntityFrameworkCore`, `Npgsql.EntityFrameworkCore.PostgreSQL`, `Microsoft.EntityFrameworkCore.Design`, `martinothamar.Mediator` with its source generator, `FluentValidation`, `xunit`, `Testcontainers.PostgreSQL`, `Microsoft.AspNetCore.Mvc.Testing`); verify `dotnet restore` succeeds and the Mediator generator runs during build.
- [x] 1.3 Add a project-architecture test that fails if any project outside `IdentityAndStaff` references types under `IdentityAndStaff.Domain` or `IdentityAndStaff.Infrastructure` (only `IdentityAndStaff.Contracts` is allowed); verify the test passes on the empty module.

## 2. Domain model

- [x] 2.1 Implement strongly-typed IDs `OperatorId` and `ServiceId` as `readonly record struct` over `Guid`; verify unit tests cover construction from `Guid`, equality, and rejection of `Guid.Empty`.
- [x] 2.2 Implement value objects `FiscalCode` (uppercase normalization, Codice Fiscale layout regex from design D9) and `VatNumber` (exactly 11 digits); verify unit tests cover the spec examples `rssmra80a01f205z` → `RSSMRA80A01F205Z`, a 15-character fiscal code, `01234567890`, and `IT01234567890`.
- [x] 2.3 Implement `PersonName` (non-blank after trim) and the `ApplicationUser : IdentityUser<Guid>` domain members `RegisterAsPending(...)` (sets `EmailConfirmed = false`, no password) and `Activate()` (sets `EmailConfirmed = true`, rejects a second activation); verify unit tests for both methods and for blank name rejection.
- [x] 2.4 Implement the `OperatorInvitation` entity: `Issue(tokenHash, now, lifetime)` rejecting lifetimes ≤ 0 or > 48 hours, `IsUsable(now)`, `Consume(now)`, and `Invalidate()`; verify unit tests with a fake `TimeProvider` cover expiry at the exact boundary, reuse, and invalidation.
- [x] 2.5 Implement `Service` (`ServiceId`, non-blank name) and `OperatorServiceQualification` with `Grant(granterId, now)` and `Revoke(revokerId, now)`; verify unit tests cover that revoking an inactive qualification throws a domain exception and that the recorded granter and revoker are kept.
- [x] 2.6 Implement a `StaffDomainException` hierarchy (`ValidationFailed`, `Conflict`, `NotFound`, `Forbidden`) so handlers throw categorized errors; verify unit tests confirm each category's error code.

## 3. Persistence (staff schema)

- [x] 3.1 Implement `StaffDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>` with `HasDefaultSchema("staff")`, entity configurations for `ApplicationUser` (`FirstName`, `LastName`, `FiscalCode`, `VatNumber`), `OperatorInvitation`, `Service`, and `OperatorServiceQualification`, and value converters for `OperatorId` and `ServiceId`; verify the project builds and the model contains only the `staff` schema.
- [x] 3.2 Add unique indexes: `FiscalCode`, `VatNumber`, `lower(Name)` on services, and the partial unique index on `(OperatorId, ServiceId) WHERE RevokedAt IS NULL`; verify integration tests against Testcontainers PostgreSQL show each duplicate insert fails with SQLSTATE `23505`.
- [x] 3.3 Generate the initial migration `InitialStaffSchema` and verify `dotnet ef migrations script` produces DDL that applies cleanly to an empty PostgreSQL database and creates the `staff` schema.
- [x] 3.4 Translate PostgreSQL unique violations (`23505`) into `StaffDomainException.Conflict` in one persistence helper; verify an integration test with two concurrent duplicate registrations results in exactly one success and one conflict.
- [x] 3.5 Document the database setup in `README.md` (connection string key, `dotnet ef database update` command); verify the documented command runs as written against a local PostgreSQL.

## 4. Identity configuration, roles, and bootstrap

- [x] 4.1 Configure `IdentityOptions`: `RequiredLength = 12`, digit, lowercase, uppercase, non-alphanumeric required, `RequireConfirmedEmail = true`, `Lockout.MaxFailedAccessAttempts = 5`, `Lockout.DefaultLockoutTimeSpan = 15 minutes`; verify integration tests through `UserManager` accept a compliant password and reject 11-character, digit-less, and symbol-less passwords.
- [x] 4.2 Implement `EmailAndLengthPasswordValidator : IPasswordValidator<ApplicationUser>` enforcing maximum length 128 and rejecting passwords that contain the email address case-insensitively; verify unit tests cover the 128 and 129-character boundary and the email-containment case.
- [x] 4.3 Configure the application cookie (`HttpOnly`, `Secure`, `SameSite = Strict`); verify an integration test sign-in response's `Set-Cookie` header includes all three attributes.
- [x] 4.4 Seed the `Operator` and `HealthDirector` roles idempotently and register the `HealthDirectorOnly` authorization policy requiring the `HealthDirector` role; verify an integration test confirms the policy rejects an authenticated `Operator` and accepts a `HealthDirector`.
- [x] 4.5 Implement `Invitations` options with `IValidateOptions<InvitationOptions>` rejecting zero, negative, and > 48-hour lifetimes (default 48 hours); verify a startup test with `Invitations:Lifetime = 72:00:00` fails with a configuration error naming `Invitations:Lifetime`.
- [x] 4.6 Implement the startup bootstrap seed: when `Bootstrap:HealthDirectorEmail` is set and no `HealthDirector` exists, create that pending account with the `HealthDirector` role and issue an invitation through the normal invitation service; verify an integration test shows running the seed twice creates exactly one account.
- [x] 4.7 Document `Bootstrap:HealthDirectorEmail` and `Invitations:Lifetime` in `README.md`, and add the new module conventions (Mediator, explicit mapping, endpoint classes, no AutoMapper) to `AGENTS.md` only if they are not already covered; verify the sections exist by reading both files.

## 5. Invitation delivery port

- [x] 5.1 Define `IInvitationDelivery` (receives the operator's email and the activation link) and a Development-only implementation that writes the link to the application log; verify a DI test shows the Development implementation is registered only when the environment is Development.

## 6. Slice: RegisterOperator

- [x] 6.1 Implement `RegisterOperatorCommand` (`FirstName`, `LastName`, `FiscalCode`, `VatNumber`, `Email`, and an optional `Roles` list), `RegisterOperatorValidator` (required fields, fiscal code and VAT format, rejects `Roles` containing `HealthDirector`), and `RegisterOperatorHandler` (pre-checks uniqueness, creates the pending account, assigns `Operator`); verify unit tests cover each validation rule and the handler's conflict path.
- [x] 6.2 Add static mapping extensions `RegisterOperatorMappings` (`ToApplicationUser`, `ToResponse`) with no AutoMapper; verify unit tests check every field is mapped and fiscal code is stored normalized.
- [x] 6.3 Expose `POST /api/staff/operators` through `RegisterOperatorEndpoint` with `HealthDirectorOnly` authorization; verify integration tests cover each scenario in `operator-accounts/spec.md` (created, missing field, blank field, malformed fiscal code, non-numeric VAT, duplicate email, duplicate fiscal code, duplicate VAT, insufficient role → 403, requested `HealthDirector` role rejected).

## 7. Slice: IssueOperatorInvitation

- [x] 7.1 Implement `IssueOperatorInvitationCommand`, its handler (generate 32 random bytes, store the SHA-256 hash, invalidate earlier unconsumed invitations in the same transaction, call `IInvitationDelivery`), and `IssueOperatorInvitationEndpoint` at `POST /api/staff/operators/{operatorId}/invitations` with `HealthDirectorOnly`; verify integration tests cover issuance, superseding of an earlier token, rejection for an active account (409), and that the stored row contains no plain-text token.

## 8. Slice: ActivateOperatorAccount

- [x] 8.1 Implement `ActivateOperatorAccountCommand` (`Token`, `Password`), `ActivateOperatorAccountValidator` (non-blank token, password length 12–128), and handler logic that validates the password through Identity's validators before consuming the token, then runs the conditional consume (design D3) and sets the password and `EmailConfirmed`; verify integration tests show a password-policy failure leaves the token usable and the account pending.
- [x] 8.2 Expose `POST /api/staff/invitations/activate` as an anonymous endpoint; verify integration tests cover success (account active, token unusable, no verification email sent), expired token, token reuse, unknown token, and that expired, reused, and unknown tokens all return the same generic error body and status.
- [x] 8.3 Verify concurrent activation with the same token by two requests succeeds exactly once; verify with an integration test that runs both requests in parallel.

## 9. Slice: SignInOperator

- [x] 9.1 Implement `SignInOperatorCommand`, its handler (`SignInManager.PasswordSignInAsync` with `lockoutOnFailure: true`, mapping not-allowed, wrong-password, and locked-out results to the generic invalid-credentials error), and `SignInOperatorEndpoint` at `POST /api/staff/sessions`; verify integration tests cover success (session cookie set), wrong password, pending account, and lockout after 5 consecutive failures.

## 10. Slice: Two-factor authentication

- [x] 10.1 Implement `EnableTwoFactorCommand` and handler (authenticator key generation, TOTP verification, `SetTwoFactorEnabledAsync(true)`), exposed as an authenticated `POST /api/staff/account/two-factor` endpoint; verify integration tests cover enabling with a valid code and rejecting an invalid code without changing state.
- [x] 10.2 Extend `SignInOperatorHandler` so that an account with 2FA enabled receives a `requiresTwoFactor` result and no session until a valid second factor is submitted; verify integration tests cover a 2FA-enabled account without a second factor (no session) and an account that never enabled 2FA (session established directly).

## 11. Slice: Services and qualifications

- [x] 11.1 Implement `RegisterServiceCommand`, validator (non-blank name), handler (case-insensitive duplicate check, `Service` creation), and `POST /api/staff/services` with `HealthDirectorOnly`; verify integration tests cover registration, duplicate name (409), and `Operator`-role caller (403).
- [x] 11.2 Implement `GrantQualificationCommand`, handler (unknown operator/service → 404, duplicate active qualification → 409, records granter and time) and `POST /api/staff/qualifications` with `HealthDirectorOnly`; verify integration tests cover each scenario in `service-qualifications/spec.md`.
- [x] 11.3 Implement `RevokeQualificationCommand`, handler (revoking an inactive or missing qualification → 404, records revoker and time) and `DELETE /api/staff/qualifications/{operatorId}/{serviceId}` with `HealthDirectorOnly`; verify integration tests cover revocation and revoke-of-missing (404), and that a revoked pair can be granted again.
- [x] 11.4 Implement the public contract `IOperatorQualificationQuery` in `IdentityAndStaff.Contracts` (`Task<bool> IsQualifiedAsync(OperatorId, ServiceId, CancellationToken)`) with its implementation in Infrastructure; verify integration tests cover qualified, revoked, and unknown-operator cases returning `true`, `false`, and `false`.
- [x] 11.5 Verify anonymous callers get 401 and `Operator`-role callers get 403 on every qualification and service endpoint; verify with an integration test matrix over the endpoints in this group.

## 12. Host composition and documentation

- [x] 12.1 Wire `Sofia.Api`: call the module's registration method, register Mediator pipeline behavior for FluentValidation, discover `IEndpoint` implementations by assembly scan, map exceptions from `StaffDomainException` to ProblemDetails (validation → 400, unauthenticated → 401, forbidden → 403, not found → 404, conflict → 409); verify a host integration test returns ProblemDetails with the correct status for one case in each category.
- [x] 12.2 Update `README.md` with the module's API surface (endpoint list and required role per endpoint) and the local run instructions; verify the documented run command starts the host and `GET` on a documented endpoint responds as described.

## 13. Integration checks

- [x] 13.1 Run the full test suite (`dotnet test`) and verify every test passes with the PostgreSQL container running.
- [x] 13.2 Run `openspec validate identity-staff-operator-registration --strict` and verify it reports no errors or warnings.
- [x] 13.3 Walk through the onboarding flow end to end (bootstrap HealthDirector → sign in → register operator → issue invitation → activate → sign in as operator → grant qualification → check qualification contract) against a local host and verify each step returns the documented result.

## Workflow follow-up

- Archive the change after the project's review requirements are satisfied.
- Verify the archived result, including that the four capability specs were synced to `openspec/specs/identity-staff/`.
