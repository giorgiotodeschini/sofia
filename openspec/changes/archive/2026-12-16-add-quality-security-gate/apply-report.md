# Apply Report: add-quality-security-gate

Evidence for the Quality & Security Gate, recorded per check as required by `specs/quality-security-gate/spec.md` (requirement: gate evidence is recorded in the apply report). Each entry lists the command or tool, the result, and the date.

## 1. Tooling prerequisites

### 1.1 SonarScanner for .NET (verified 2026-12-16)

- Tool: `dotnet-sonarscanner` **12.1.0** (global tool, `~/.dotnet/tools`). Installed; `dotnet sonarscanner --version` reports `SonarScanner for .NET 12.1`.
- Syntax confirmed with `dotnet sonarscanner begin /?` (`--help` is not supported by this scanner):
  - Project key: `/key:<project_key>` (short form `/k:`).
  - Token: `/d:sonar.token=<token>` at `begin`, and at `end` (the token is the only property passed to `end`).
  - Coverage report: `/d:sonar.cs.opencover.reportsPaths=<path>` for Coverlet OpenCover output (confirmed in the SonarQube Cloud .NET coverage documentation).
  - Organization: `/o:giorgiotodeschini`. Corrected during 5.2: the scanner rejects the `/d:sonar.organization` property and requires the `/o:` prefix (see 5.2, deviation 1).
- Token source: environment variable `SONAR_TOKEN` (present in the environment; its value is not recorded here). The `.env` file is gitignored and was not read during this apply.
- Result: **pass** (prerequisite available).

### 1.2 Vulnerable package check (2026-12-16)

- Command: `dotnet list package --vulnerable --include-transitive` (run from repository root; `Sofia.slnx` form also works: `dotnet list Sofia.slnx package --vulnerable --include-transitive`).
- Exit code: `0`.
- Output: all five projects reported "has no vulnerable packages given the current sources" (`Sofia.Api`, `IdentityAndStaff`, `Architecture.Tests`, `IdentityAndStaff.IntegrationTests`, `IdentityAndStaff.Tests`).
- Result: **pass**.

### 1.3 Trivy and Docker availability (2026-12-16)

- Trivy: **not installed** (`trivy: command not found`). Environment prerequisite. Not required for this change (see 5.5); must be installed before any change that touches container, IaC, or artifact configuration.
- Docker: **present** (Docker 29.10.1, daemon reachable). Available for conditional OWASP ZAP runs; ZAP image not pulled during this apply (not required, see 5.5).
- Result: **pass** with Trivy recorded as an environment prerequisite.

## 2. AGENTS.md gate

Added section `## 6. Quality & Security Gate` to `AGENTS.md` (sections 6.1 to 6.6, lines 43-75), covering:

- 6.1 build (`0` warnings, `0` errors, verified 2026-12-16 with `--no-incremental`: 0 warnings, 0 errors) and full test run (verified 2026-12-16: 178 passed, 0 failed: Architecture 35, IdentityAndStaff.Tests 75, IntegrationTests 68).
- 6.2 SonarQube sequence with the flags verified in 1.1, the MCP queries, and the triage rules. The organization flag was corrected to `/o:` and the coverage path was changed to a run-scoped folder during 5.2; both are validated by the successful run (see 5.2).
- 6.3 dependency checks (verified in 1.2; `npm audit` not applicable until a `package.json` exists; none exists today).
- 6.4 conditional Trivy and ZAP triggers matching the spec wording. Trivy missing (1.3); Docker available.
- 6.5 coverage exception (actual value, 80% target, date).
- 6.6 archiving rule.

Check 2.4 (English and consistency): the new section is ASCII-only and in English; it does not contradict sections 1-5 (Core Directives, Architectural Patterns, Technology Stack, Domain Invariants, Workflow Expectations). Result: **pass**.

## 3. openspec/config.yaml context

Added a short `Quality & Security Gate` summary to the `context` field of `openspec/config.yaml` (inside the existing engineering-rules block), pointing to `AGENTS.md` section 6.

- 3.1 YAML parses with `yaml.safe_load` (`schema: spec-driven`); `openspec context --json` still resolves the root `/home/giorgio/Projects/sofia` (`openspec_root`). Result: **pass**.
- 3.2 `context` length: 4,044 bytes (limit 51,200). Result: **pass**.
- `openspec validate add-quality-security-gate --strict`: valid.

## 4. README.md

Added section `## Quality & Security Gate` at the end of `README.md` (tools and environment, build/test/dependency commands, SonarQube sequence, conditional scans).

- Build and `dotnet list package --vulnerable --include-transitive`: run as written during this apply (see 5.1 and 1.2). Result: **pass**.
- SonarQube `begin`/`end` block: identical to the one in `AGENTS.md` 6.2; executed and verified in 5.2.
- Trivy: **not run**; marked as a prerequisite not installed on this machine (see 1.3).
- OWASP ZAP: **not run** (baseline scan requires a running API). The image reference was checked with `docker manifest inspect ghcr.io/zaproxy/zaproxy:stable` (exit 0, image exists) without pulling it.
- Observed pre-existing issue, not changed by this change: in `README.md` the fenced code block under `### Repository Structure` is not closed before `### Architecture Tests`.

## 5. Gate run on this change

All checks below were run on 2026-12-16 during this apply.

### 5.1 Build and test (`dotnet test Sofia.slnx --configuration Release`)

- `dotnet build Sofia.slnx --configuration Release --no-incremental`: exit `0`, **0 warnings**, **0 errors**.
- `dotnet test Sofia.slnx --configuration Release`: exit `0`, **178 passed, 0 failed, 0 skipped** (Architecture.Tests 35, IdentityAndStaff.Tests 75, IdentityAndStaff.IntegrationTests 68).
- Result: **pass**.

### 5.2 SonarQube Cloud sequence and Quality Gate

- Sequence run: `begin` (exit 0) → `build --no-incremental` (exit 0) → `test --no-build` with OpenCover coverage in `TestResults/sonar-coverage/<RUN_ID>` (exit 0) → `end` (exit 0). Result line: `ANALYSIS SUCCESSFUL`; post-processing succeeded. Run id `20261216-004659`. The token was not written to the log.
- Three OpenCover reports were imported (one per test assembly).
- Quality Gate status for `giorgiotodeschini_sofia` (`get_project_quality_gate_status`): **OK**. Conditions: new reliability rating 1 (OK), new security rating 1 (OK), new maintainability rating 1 (OK), new coverage 94.4 vs 80 (OK), new duplicated lines 0.0 vs 3 (OK), new hotspots reviewed 100.0 vs 100 (OK).
- Result: **pass**.

**Deviations found and fixed during this run:**

1. The first `begin` failed with: `Please use the parameter prefix '/o:' to define the organization of the project instead of injecting this organization with the help of the 'sonar.organization' property.` The `/d:sonar.organization` form in `AGENTS.md` (6.2) and `README.md` was replaced with `/o:"giorgiotodeschini"`. The failed attempt also made `end` fail; no analysis was uploaded from it.
2. The first attempt wrote coverage into a shared `TestResults/sonar-coverage` folder. The gate procedure now uses a run-scoped folder `TestResults/sonar-coverage/$RUN_ID`, so stale reports are never matched. The folder from the failed attempt was **not deleted** (the sandbox policy blocks deletion). It is gitignored and not referenced by the gate.

### 5.3 Coverage status against the 80% target

- New-code coverage: **94.4%** (target 80%). Overall coverage: **92.1%** (line coverage 93.8%). New lines to cover: 14.
- Result: **the coverage condition passes**. No coverage exception is needed for this run. The earlier readings in `proposal.md` (new-code 12.5%, overall 1.3%) came from earlier analyses; this apply did not establish their cause.
- The exception rule in `AGENTS.md` 6.5 remains in force for any future run where the condition is below 80%.

### 5.4 Open issues and security hotspots (SonarQube MCP)

- `search_sonar_issues_in_projects` (statuses `OPEN`, `CONFIRMED`; qualities `SECURITY`, `RELIABILITY`): **0 issues**.
- `search_security_hotspots` (status `TO_REVIEW`): **0 hotspots**.
- Measures: vulnerabilities 0, bugs 0, security hotspots 0, code smells 0.
- Result: **pass**. No issue status was changed.

### 5.5 Trivy, ZAP, and npm audit decisions

- **Trivy: not required.** This change adds or modifies only Markdown, YAML documentation config (`openspec/config.yaml`), and the OpenSpec change files. No Dockerfile, IaC, or artifact configuration is touched.
- **OWASP ZAP: not required.** No API endpoint, authentication, or authorization behavior is changed.
- **npm audit: not applicable.** No `package.json` exists in the repository.
- Result: **pass** (decisions recorded with reasons).
