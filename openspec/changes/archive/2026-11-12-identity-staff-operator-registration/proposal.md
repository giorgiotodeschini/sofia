# Proposal

## Why

Project SOFIA cannot yet represent the people who staff its operational services. Without an operator registry, there is no identity to attach availabilities or shift assignments to, and no way to limit which operators may work on which services. The `IdentityAndStaff` bounded context is the foundation the other three contexts depend on, so its first vertical slice must land before ShiftManagement, SchedulingEngine, or AuditAndOverrides can be built.

## What Changes

- Introduce the `IdentityAndStaff` module as the first backend vertical slice, backed by ASP.NET Core Identity with `Guid` keys and a dedicated `staff` PostgreSQL schema.
- Add `ApplicationUser` (extending `IdentityUser<Guid>`) with personal details, Fiscal Code (Codice Fiscale), and VAT Number (Partita IVA) for freelance operators.
- Add administrative operator registration performed by a `HealthDirector`, including complete personal details and an email address.
- Add a time-bounded, single-use invitation token (configurable, capped at 48 hours) and an activation flow where the operator sets an initial password. Email verification is skipped because accounts are invitation-only.
- Define the system roles `Operator` and `HealthDirector` (Administrator is treated as the same authority; see design).
- Enforce a secure password complexity policy and offer optional account-level Two-Factor Authentication (2FA).
- Add `Service` (operational service reference) and `OperatorServiceQualification` (operator-to-service authorization) entities with strongly-typed IDs (`OperatorId`, `ServiceId`).
- Restrict all service qualification management endpoints to `HealthDirector`.
- Expose the module through Minimal API endpoint classes grouped per vertical slice, using FluentValidation for request validation, the open-source `martinothamar/Mediator` library for dispatch, and explicit static mapping extension methods (no AutoMapper).

No existing behavior is changed; this is a greenfield module.

## Capabilities

### New Capabilities

- `identity-staff/operator-accounts`: Operator registry - creating operator accounts with personal details, Fiscal Code, VAT Number, and email; the `ApplicationUser` profile and its validation rules.
- `identity-staff/operator-invitations`: Administrative invitation workflow - generating time-bounded invitation tokens, delivering the activation link, and activating the account by setting the initial password.
- `identity-staff/access-control`: Roles (`Operator`, `HealthDirector`), role-based authorization rules, password complexity policy, and optional account-level 2FA.
- `identity-staff/service-qualifications`: Operational services and the qualification (abilitation) mapping that authorizes an operator to work on a given service, managed exclusively by the Health Direction.

### Modified Capabilities

None. No specs exist yet under `openspec/specs/`.

## Impact

- **Code**: New `src/Modules/IdentityAndStaff/` module and `src/Sofia.Api/` composition wiring (none exists yet; the repository currently contains only documentation and the OpenSpec workspace).
- **Database**: New PostgreSQL schema `staff` holding ASP.NET Core Identity tables, operator profile data, invitation tokens, services, and qualifications, managed through EF Core migrations.
- **APIs**: New HTTP endpoints for operator registration, invitation issuance, invitation activation, role-protected qualification management, and 2FA enablement.
- **Dependencies**: ASP.NET Core Identity, EF Core with the PostgreSQL provider, `martinothamar/Mediator`, FluentValidation.
- **Security**: Introduces authentication and authorization for the platform; password policy and invitation token handling are security-sensitive.
- **Downstream contexts**: ShiftManagement, SchedulingEngine, and AuditAndOverrides will reference operators and services only through the public contracts this module exposes.
