# Tasks

## 1. Credential removal (security, first priority)

- [x] 1.1 Confirm with the operator that the `sofia_admin` database password has been rotated outside the repository, and that the new value is available in each environment; verify by recording the confirmation in the apply report before any commit
- [x] 1.2 Remove the hard-coded `Password` from `ConnectionStrings:Sofia` in `src/Sofia.Api/appsettings.json` and verify with `git grep -n -i password -- src/Sofia.Api` that no password value remains in tracked files
- [x] 1.3 Check `src/Sofia.Api/appsettings.Development.json` for credentials and verify the result is recorded in the apply report (fix it the same way if a credential is found)
- [x] 1.4 Update `README.md` with the required settings (`ConnectionStrings__Sofia` and `SOFIA_DESIGN_TIME_CONNECTION_STRING`) and how to set them with environment variables or `dotnet user-secrets`; verify the README instructions run as written on a clean checkout

## 2. Design-time factory and host startup

- [x] 2.1 Change `StaffDbContextFactory` to throw `InvalidOperationException` naming `SOFIA_DESIGN_TIME_CONNECTION_STRING` when it is unset and remove the `postgres/postgres` default; verify with a unit test that the exception message names the variable
- [x] 2.2 Verify that a missing `ConnectionStrings:Sofia` makes the host fail at startup with a configuration error naming the setting; verify with an integration or startup test
- [x] 2.3 Change `app.Run()` to `await app.RunAsync()` in `src/Sofia.Api/Program.cs`; verify with `dotnet build Sofia.slnx` producing no `S6966` finding and the existing API tests still passing

## 3. Test quality

- [x] 3.1 Add one meaningful assertion to `LifetimeOfExactlyFortyEightHours_StartsSuccessfully` in `tests/Modules/IdentityAndStaff.Tests/Invitations/InvitationOptionsStartupTests.cs`; verify with `dotnet test` on that test class that it passes and that it fails if the bound lifetime is changed
- [x] 3.2 Hoist the constant array in `tests/Modules/IdentityAndStaff.IntegrationTests/Persistence/UniqueConstraintTests.cs` (CA1861) to a `static readonly` field; verify with `dotnet test` on the integration test project

## 4. Analyzer and maintainability fixes

- [x] 4.1 Verify with Context7 the supported way to satisfy `WebApplicationFactory<Program>` without a public `Program` (D4), then resolve `ASP0027` in `src/Sofia.Api/Program.cs` accordingly; verify `dotnet build Sofia.slnx` shows no `ASP0027` warning and the integration tests still resolve `Program`
- [x] 4.2 Change the declared types of the `internal`/`private` members flagged by `CA1859` (`StaffDbContextExtensions.ConstraintErrors`, `ValidationBehavior.ToException` parameter, `ModuleBoundaryRules.ForbiddenLayerDependencies`, `SourceRepository.Load` return type) to the concrete types; verify `dotnet build Sofia.slnx` shows no `CA1859` warning
- [x] 4.3 Replace the `ContainsKey` + indexer pattern in `tests/Architecture.Tests/Rules/NamingConventionRules.cs` with `TryGetValue` (CA1854); verify the architecture tests pass
- [x] 4.4 Add `Migrations/**` scoping for `CA1861` in `.editorconfig` (verify the exact setting with Context7 first) and do NOT edit the generated migration file; verify `dotnet build Sofia.slnx` shows no `CA1861` warning from `20261112214924_InitialStaffSchema.cs`
- [x] 4.5 Convert each `new Regex(...)` flagged by `SYSLIB1045` in `tests/Architecture.Tests/Rules/NamingConventionRules.cs`, `Rules/SliceBypassRules.cs`, and `Support/CSharpSourceFile.cs` to `[GeneratedRegex]` partial methods (verify the attribute usage with Context7 first); verify the architecture tests pass and `dotnet build Sofia.slnx` shows no `SYSLIB1045` warning

## 5. Verification

- [x] 5.1 Run `dotnet test Sofia.slnx` and verify 0 warnings and all architecture, unit, and integration tests pass
- [x] 5.2 Run the SonarQube scan (`dotnet sonarscanner begin` → `dotnet build Sofia.slnx --configuration Release` → `dotnet sonarscanner end`) and verify through the SonarQube MCP that the open-issue count is below 24 and that no `csharpsquid:S2068`, `csharpsquid:S6966`, or `csharpsquid:S2699` issue remains open
- [x] 5.3 Write the apply report listing each original issue key with its final status (fixed, or left open with the reason), so every one of the 24 issues is accounted for

## Workflow follow-up

- Mark the issues that were fixed in SonarQube only after the scan confirms them; do not change issue statuses (accept or false positive) without an explicit request.
- Archive the change after review and after the rotated credential is confirmed in every environment.
