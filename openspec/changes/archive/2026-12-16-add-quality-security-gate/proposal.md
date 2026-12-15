# Proposal

## Why

Project SOFIA has no deterministic gate that an OpenSpec change must pass before it is finalized or archived. Quality and security checks are run ad hoc, so a change can be archived with failing tests, unreviewed SonarQube issues, or known vulnerable packages. The SonarQube Cloud quality gate on `giorgiotodeschini_sofia` is currently in `ERROR` (new-code coverage 12.5% against an 80% threshold; overall coverage 1.3%), and nothing in the workflow records that state. A written, repeatable gate makes these checks explicit now, before more Identity & Staff features land.

## What Changes

- Add a **Quality & Security Gate** section to `AGENTS.md` that every OpenSpec change must satisfy before `/opsx-archive` (or any finalization step) runs. The section defines the checks, pass/fail criteria, and the evidence to record.
- Add the same gate, as a short normative summary, to the `context` field of `openspec/config.yaml` so that planning and archive instructions carry it into every change.
- Gate checks, in order:
  1. **Build and test:** `dotnet test Sofia.slnx --configuration Release` passes across unit, integration, and architecture tests, and the build reports 0 warnings.
  2. **SonarQube Cloud (CLI + MCP):** `dotnet sonarscanner begin` → build and test with coverage → `dotnet sonarscanner end` for organization `giorgiotodeschini` and project `giorgiotodeschini_sofia`. Open issues and security hotspots are queried through the SonarQube MCP server; blocking security and bug issues are remediated; the quality gate status is recorded, including the coverage condition against its 80% target.
  3. **Dependency and security checks:** `dotnet list package --vulnerable --include-transitive` must report no vulnerable packages; `npm audit` applies once frontend packages exist; Trivy scans run when container, IaC, or artifact configuration is touched; OWASP ZAP DAST checks run for API, authentication, or other security-sensitive changes.
  4. **Archiving rule:** `/opsx-archive` is blocked until every gate check passes, or until each non-passing item is explicitly documented in the change's apply report as an intentional non-blocking item or an environment prerequisite with its reason.
- Coverage below the 80% target is **not** a blocking failure while it is documented with its current value. This is an explicit, temporary exception until unit test coverage grows; the gate must still report the actual value every time.
- Add a new capability spec `quality-security-gate` that states the gate as testable requirements (pass criteria, evidence, and the archive block).
- Update `README.md` with the new commands (`dotnet sonarscanner`, `dotnet list package --vulnerable`, Trivy, ZAP, `npm audit`), as required by the project context whenever commands change.

## Capabilities

### New Capabilities
- `quality-security-gate`: the deterministic verification gate (build and test, SonarQube Cloud analysis, dependency and security scans, DAST when applicable) that an OpenSpec change must pass, or document exceptions for, before it is finalized or archived. It is cross-cutting project governance rather than a module behavior, so it sits at the top level of `openspec/specs/` instead of under a bounded context.

### Modified Capabilities
<!-- None. No existing product behavior under openspec/specs/ changes. -->

## Impact

- **Governance documents:** `AGENTS.md` (new gate section and archive rule) and `openspec/config.yaml` (`context` field).
- **Documentation:** `README.md` (new verification commands and environment prerequisites).
- **Specs:** new `openspec/specs/quality-security-gate/spec.md` after the change is archived.
- **Systems and tooling (prerequisites, not added to the repository):** `dotnet-sonarscanner` tool, a `SONAR_TOKEN` available through the gitignored `.env` or the environment, Trivy and Docker/OWASP ZAP for the conditional scans, and `npm` once frontend packages exist.
- **Code and runtime behavior:** none. No application source, module, or database schema changes.
- **Not changed:** the archive command files under `.pi/prompts/` and `.opencode/`. The gate is enforced through `AGENTS.md` and the `config.yaml` context; updating command prompts is a separate follow-up if desired.
- **Dependencies:** none added to the project.
