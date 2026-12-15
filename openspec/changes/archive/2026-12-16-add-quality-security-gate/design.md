# Design

## Context

The gate's requirements are defined in `specs/quality-security-gate/spec.md`; this document covers where the gate lives and how it is run. Current state observed on `giorgiotodeschini_sofia` (SonarQube Cloud): the quality gate is `ERROR` solely on new-code coverage (12.5% against an 80% condition); security, reliability, maintainability, duplication, and hotspot-review conditions pass; overall coverage is 1.3% over 2,192 lines of code. The repository has no SonarQube, Trivy, or ZAP configuration yet. `.env` (gitignored) is the existing place for local secrets, and `README.md` already documents the architecture test command.

Agents read `AGENTS.md` for conventions and `openspec/config.yaml` `context` is injected into every planning artifact, so those two files are the only places that reach every change without extra tooling.

## Goals / Non-Goals

**Goals:**
- A single, unambiguous gate definition that an agent can follow without interpretation: exact commands, pass/fail rules, and what to record.
- Coverage status is always visible against the 80% target and cannot silently disappear from the record.
- Secrets (the Sonar token) never enter tracked files.

**Non-Goals:**
- No CI/CD pipeline, Docker image, or scanner-wrapper script in this change. A `scripts/quality-gate` wrapper is a possible follow-up once the commands are proven.
- No change to SonarQube issue statuses; triage stays user-driven per the spec.
- No change to the archive command prompts under `.pi/prompts/` or `.opencode/` (see proposal Impact).
- No application code, test, or database change.

## Decisions

**Decision 1: Gate definition lives in `AGENTS.md`, with a summary in `config.yaml` `context`.**
`AGENTS.md` holds the full procedure (commands, criteria, evidence). The `config.yaml` context holds a short normative summary so planning artifacts see the gate. Alternative considered: a standalone `docs/quality-gate.md`. Rejected because agents would have to be told to open it, which is exactly the non-determinism this change removes.

**Decision 2: Coverage below 80% is a documented non-blocking item, not a failure.**
The Sonar condition is `ERROR` today; treating it as blocking would make every change unarchivable until coverage grows well past 12.5%. The exception is accepted only when the apply report records the actual value and the 80% target, and the gate reruns the value each time. Alternative considered: hard-fail and wait for coverage. Rejected as impractical for this stage; the exception is explicit and reviewable so it cannot become silent.

**Decision 3: Sonar token from environment only.**
The scanner receives the token via the `SONAR_TOKEN` environment variable (from `.env` or the shell), passed as `/d:sonar.token="$SONAR_TOKEN"`. Commands that echo the token or write it to files are forbidden. This follows the credentials rule from the `database-credentials` spec.

**Decision 4: Trivy and ZAP are conditional, triggered by what a change touches.**
Trivy runs only when container, IaC, or artifact configuration changes; ZAP runs only for API, authentication, or authorization changes. Running both always would add Docker and runtime prerequisites to every change, which the gate can't assume exist. The trigger list is in AGENTS.md so it is deterministic.

**Decision 5: Evidence is recorded in the change's apply report.**
Each check records command or tool, result, and date in the change directory. This keeps the evidence with the change and versioned in git, and avoids depending on external dashboards for the archive decision (the SonarQube status is still recorded there as the source of truth for the Quality Gate).

**Decision 6: Exact `dotnet sonarscanner` flags are verified at apply time.**
Context7 returned only the Java `sonar-scanner-cli` documentation, not the .NET `dotnet sonarscanner` tool. The apply step must confirm the `begin`/`end` flags (`/k`, `/o`, `/d:sonar.token`, coverage report paths) with `dotnet sonarscanner begin --help` before writing them into AGENTS.md, and record the verified version.

## Risks / Trade-offs

- **[Scanner or ZAP environment missing on a machine]** → Gate records it as an environment prerequisite with reason; archive is allowed only with that documentation (spec: archiving requirement).
- **[Coverage exception becomes permanent]** → Exception requires the actual value and target to be written every time; revisit when the Sonar coverage condition changes or coverage rises.
- **[SonarQube MCP unreachable]** → The SonarQube check is treated as not passed until the status can be read; no assumed-green result.
- **[Gate is slow for small changes]** → Conditional scans (Decision 4) and the fact that the build/test step is the only always-on check keep the cost proportional.
- **[Commands drift from the scanner version]** → Decision 6 requires recording the verified scanner version in AGENTS.md.

## Migration Plan

Not applicable to running systems. Deploy = merge the edited `AGENTS.md`, `openspec/config.yaml`, and `README.md`. Rollback = revert those three files; no data or runtime state is affected.

## Open Questions

- Which ZAP mode (baseline or full scan) applies to the first API change? This can be decided when the first security-sensitive change runs the gate, without changing the spec.
