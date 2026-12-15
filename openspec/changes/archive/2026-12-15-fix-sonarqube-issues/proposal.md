# Proposal

## Why

SonarQube Cloud reports 24 open issues on `giorgiotodeschini_sofia` (0 security hotspots to review). Five are security or reliability problems: three hard-coded credential findings (one of them a real-looking database password committed in `src/Sofia.Api/appsettings.json`, present in the initial commit history), one blocking test without assertions, and one unawaited `RunAsync` call. The remaining 19 are maintainability and performance findings in production and test code (Roslyn `CA*` and `SYSLIB1045` rules, plus an ASP.NET Core analyzer warning). Fixing them now keeps the quality gate green before more Identity & Staff features land.

## What Changes

- Remove the hard-coded database password from `src/Sofia.Api/appsettings.json` and require the connection string to come from environment variables or user secrets. The design-time `StaffDbContextFactory` stops falling back to a built-in `postgres/postgres` credential.
- **BREAKING** (developer workflow only): `dotnet ef` commands against the staff schema need `SOFIA_DESIGN_TIME_CONNECTION_STRING` (or the equivalent configured value) to be set. Without it the factory fails fast with a clear message.
- Rotate the database password that was committed to git. This is an operational step outside the repository and is a prerequisite for merging the change.
- Await `app.RunAsync()` in `src/Sofia.Api/Program.cs`.
- Add a meaningful assertion to `LifetimeOfExactlyFortyEightHours_StartsSuccessfully` so the test verifies behavior, not only that no exception is thrown.
- Fix the remaining maintainability and performance findings (`CA1854`, `CA1859`, `CA1861`, `SYSLIB1045`, `ASP0027`) with the smallest change that keeps public contracts and test entry points intact. Generated migration code is handled by scope, not by manual edits.
- No functional or user-visible behavior changes beyond the configuration requirement above.

## Capabilities

### New Capabilities
- `identity-staff/database-credentials`: how the Identity & Staff persistence layer obtains its database connection string. It forbids hard-coded credentials in source and configuration files and requires the connection string to come from an environment or secret store, failing fast when it is missing.

### Modified Capabilities
<!-- None. The other changes are refactors and analyzer fixes that do not alter spec-level behavior. -->

## Impact

- **Configuration:** `src/Sofia.Api/appsettings.json`, `src/Sofia.Api/appsettings.Development.json`, and README setup instructions (project setup changes, so README must be updated per AGENTS.md).
- **Persistence:** `src/Modules/IdentityAndStaff/Infrastructure/Persistence/StaffDbContextFactory.cs` and `StaffDbContextExtensions.cs`.
- **Host:** `src/Sofia.Api/Program.cs`.
- **Validation:** `src/Modules/IdentityAndStaff/Infrastructure/Validation/ValidationBehavior.cs`.
- **Tests:** `tests/Modules/IdentityAndStaff.Tests/Invitations/InvitationOptionsStartupTests.cs`, `tests/Modules/IdentityAndStaff.IntegrationTests/Persistence/UniqueConstraintTests.cs`, and `tests/Architecture.Tests/` (`Rules/*.cs`, `Support/*.cs`).
- **Generated code:** `src/Modules/IdentityAndStaff/Infrastructure/Migrations/` is excluded from manual edits.
- **Systems:** SonarQube Cloud project `giorgiotodeschini_sofia` (re-scan expected to show the open issues dropping); a new credential must be provisioned in the developer and deployment environments.
- **Dependencies:** none added.
