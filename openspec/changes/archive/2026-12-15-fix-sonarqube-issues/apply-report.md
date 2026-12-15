# Apply report: fix-sonarqube-issues

## SonarQube result

- Baseline (before this change): 24 open issues on `giorgiotodeschini_sofia`, 0 security hotspots to review.
- Final re-scan (analysis `AaJ71dcv8WE7rvSylwWd`, processing task SUCCESS): **0 open issues**.
- An intermediate scan found one new BLOCKER (`S2699`) on the new startup test. It was fixed with an assertion and the final scan is clean.
- No issue status was changed manually (no accept, no false positive). Every issue closed because the code no longer triggers the rule.

## Original issues and final status

| # | Key | Rule | Location | Status |
|---|---|---|---|---|
| 1 | AaJ7pY0_zrTRUf8wmk2C | csharpsquid:S2068 | `StaffDbContextFactory.cs` | Fixed: default `postgres/postgres` removed, the variable is required |
| 2 | AaJ6DPr8MjRPlxpRYwMK | json:S2068 | `appsettings.json` | Fixed: connection string removed (kept in user secrets) |
| 3 | AaJ7pY1TzrTRUf8wmk2H | csharpsquid:S2068 | `appsettings.json` | Fixed: same as #2 |
| 4 | AaJ7pY1OzrTRUf8wmk2F | csharpsquid:S6966 | `Program.cs` | Fixed: `await app.RunAsync()` |
| 5 | AaJ7pY1szrTRUf8wmk2X | csharpsquid:S2699 | `InvitationOptionsStartupTests.cs` | Fixed: assertion added (see limitation below) |
| 6 | AaJ7pY1OzrTRUf8wmk2G | external_roslyn:ASP0027 | `Program.cs` | Fixed: `public partial class Program` removed |
| 7 | AaJ7pYzwzrTRUf8wmk2B | external_roslyn:CA1859 | `StaffDbContextExtensions.cs` | Fixed: field type changed to `Dictionary` |
| 8 | AaJ7pY1KzrTRUf8wmk2E | external_roslyn:CA1859 | `ValidationBehavior.cs` | Fixed: parameter type changed to `List` |
| 9 | AaJ7pY1bzrTRUf8wmk2O | external_roslyn:CA1859 | `ModuleBoundaryRules.cs` | Fixed: field type changed to `Dictionary` |
| 10 | AaJ7pY1ezrTRUf8wmk2P | external_roslyn:CA1859 | `SourceRepository.cs` | Fixed: return type changed to `List` |
| 11 | AaJ7pY1GzrTRUf8wmk2D | external_roslyn:CA1861 | `Migrations/20261112214924_InitialStaffSchema.cs` | Fixed by scope: `generated_code = true` in `.editorconfig`, generated file untouched |
| 12 | AaJ7pY1kzrTRUf8wmk2W | external_roslyn:CA1861 | `UniqueConstraintTests.cs` | Fixed: array hoisted to a `static readonly` field |
| 13 | AaJ7pY1ZzrTRUf8wmk2N | external_roslyn:CA1854 | `NamingConventionRules.cs` | Fixed: `TryGetValue` |
| 14 | AaJ7pY1ZzrTRUf8wmk2M | external_roslyn:SYSLIB1045 | `NamingConventionRules.cs` | Fixed: `[GeneratedRegex]` property |
| 15 | AaJ7pY1WzrTRUf8wmk2I | external_roslyn:SYSLIB1045 | `SliceBypassRules.cs` | Fixed: `[GeneratedRegex]` property |
| 16 | AaJ7pY1WzrTRUf8wmk2J | external_roslyn:SYSLIB1045 | `SliceBypassRules.cs` | Fixed: `[GeneratedRegex]` property |
| 17 | AaJ7pY1WzrTRUf8wmk2K | external_roslyn:SYSLIB1045 | `SliceBypassRules.cs` | Fixed: `[GeneratedRegex]` property |
| 18 | AaJ7pY1WzrTRUf8wmk2L | external_roslyn:SYSLIB1045 | `SliceBypassRules.cs` | Fixed: `WhitespaceRun` generated regex |
| 19 | AaJ7pY1hzrTRUf8wmk2S | external_roslyn:SYSLIB1045 | `CSharpSourceFile.cs` | Fixed: `[GeneratedRegex]` property |
| 20 | AaJ7pY1hzrTRUf8wmk2T | external_roslyn:SYSLIB1045 | `CSharpSourceFile.cs` | Fixed: `[GeneratedRegex]` property |
| 21 | AaJ7pY1hzrTRUf8wmk2U | external_roslyn:SYSLIB1045 | `CSharpSourceFile.cs` | Fixed: `[GeneratedRegex]` property |
| 22 | AaJ7pY1hzrTRUf8wmk2V | external_roslyn:SYSLIB1045 | `CSharpSourceFile.cs` | Fixed: `[GeneratedRegex]` property |
| 23 | AaJ7pY1hzrTRUf8wmk2Q | external_roslyn:SYSLIB1045 | `CSharpSourceFile.cs` | Fixed: `WhitespaceRun` generated regex |
| 24 | AaJ7pY1hzrTRUf8wmk2R | external_roslyn:SYSLIB1045 | `CSharpSourceFile.cs` | Fixed: `WhitespaceRun` generated regex |

## Startup validation (task 2.2)

- `AddStaffPersistence(configuration)` binds the `ConnectionStrings` section to `StaffConnectionStringOptions` and validates it with `ValidateOnStart`, following the same pattern as `InvitationOptions` and `BootstrapOptions`.
- A missing or blank `ConnectionStrings:Sofia` stops the host at startup with an `OptionsValidationException` that names the setting. Covered by `StaffConnectionStringStartupTests`.
- The DbContext still reads the connection string when it is created, so no database access happens during validation.

## Test results

- `dotnet test Sofia.slnx --configuration Release`: 178 passed, 0 failed (35 architecture, 75 unit, 68 integration).
- Standard Release build: 0 warnings, 0 errors.

## Limitations and open items

- **Task 1.1 (confirmed by the operator):** the `sofia_admin` password was rotated outside the repository, and the connection string is stored with `dotnet user-secrets` (`ConnectionStrings:Sofia`).
- **Task 1.4 (verified):** the README steps were run on a clean copy of the working tree, against a throwaway PostgreSQL 18 container on port 55432 (the existing server on 5432 was left untouched). `dotnet restore`, `dotnet ef database update` (migration `20261112214924_InitialStaffSchema` applied, the database was created automatically), `dotnet user-secrets set`, `dotnet run`, and `GET /` (`Hello World!`) all succeeded. `POST /api/staff/sessions` reached the database and returned 401 for unknown credentials. The copy used a different `UserSecretsId`, so the operator's secret store was not modified. The README was missing the `dotnet restore` step, which was added as step 1. The README itself contains only placeholders, no real credentials.
- **Task 3.1 (limit accepted by the operator):** the assertion checks `48h`, which is also the default, so it does not detect a binding regression for that boundary test. The operator accepted this limit. The new startup tests use a non-default value and do verify binding.
- **ASP0027 verification:** Context7 returned no result for this analyzer. The removal follows the Microsoft Learn page for ASP0027, which says the declaration is no longer required.
- **Analyzer visibility:** these rules are not printed by a standard build. Verification of CA/SYSLIB/ASP0027 used `-p:AnalysisLevel=latest-all -p:EnforceCodeStyleInBuild=true` locally, plus the SonarQube re-scan as the final check. The project itself was not changed to enable them.
- **Git:** `src/Sofia.Api/Sofia.Api.csproj` contains the `UserSecretsId` added by `dotnet user-secrets init` and a line-ending/BOM change. Commit it with the rest.
- **Git history:** the old password is still in commit `41469fc`. Rotation (confirmed by the operator) is the mitigation. History rewriting is out of scope.
