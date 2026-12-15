# AGENTS.md - AI Coding Assistant Guidelines

This file defines the architectural boundaries, coding standards, and Specification-Driven Development (SDD) workflow for AI agents (e.g., OpenCode, PI) operating in **Project SOFIA**.

## 1. Core Directives & Language Rule
* **Strict English Policy:** All specifications (`/openspec`), source code, namespaces, class/method names, comments, commit messages, and documentation **must be written in English**.
* **Specification-Driven Development (SDD):** Before implementing any new feature or vertical slice, always read `openspec/config.yaml` and the corresponding specification file under `openspec/specs/`. Never write business logic that contradicts an approved spec.

## 2. Architectural Patterns
* **Modular Monolith:** Modules under `src/Modules/` (`IdentityAndStaff`, `ShiftManagement`, `SchedulingEngine`, `AuditAndOverrides`) must remain strictly decoupled[cite: 1]. Cross-module communication must happen via well-defined public contracts/integration events—never by directly referencing another module's internal `Domain` or `Infrastructure` assemblies.
* **Vertical Slice Architecture:** Organize features inside each module by business capability / use case (e.g., `Features/Operators/RegisterOperator/`) rather than technical layers[cite: 1]. Each slice encapsulates its Request/Command, Validator, Handler, and Endpoint.
* **Domain-Driven Design (DDD):** Use rich domain models (`AggregateRoot`, `Entity`, `ValueObject`, `DomainException`) inside each module's core[cite: 1, 2]. Avoid anemic domain models; enforce invariants (like shift rest rules and qualification checks) inside domain entities and value objects[cite: 1].

## 3. Technology Stack Conventions
* **Backend (.NET 10):**[cite: 1]
  * Use Minimal APIs or clean feature endpoints grouped by module.
  * Use primary constructors, `record` types for DTOs/Commands/Queries, and strong typing (strongly-typed IDs for entities like `OperatorId`, `ServiceId`, `ShiftId`).
  * Enforce input validation using FluentValidation before hitting domain handlers.
  * Dispatch commands and queries through the open-source `martinothamar/Mediator` library (source-generated, no reflection). Do not use MediatR or other commercially licensed mediators.
  * Do not use AutoMapper. Map between entities, DTOs, and commands with explicit, static C# extension classes (for example `OperatorMappings.ToResponse(this ApplicationUser user)`).
  * Each vertical slice exposes its endpoint as a dedicated endpoint class that implements the module's `IEndpoint` contract. The host discovers and maps these classes; it does not declare routes inline.
* **Database (PostgreSQL + EF Core):**[cite: 1]
  * Isolate database schemas per module (e.g., `staff`, `shifts`, `scheduling`, `audit`) within the shared PostgreSQL instance.
  * Ensure all override actions in `AuditAndOverrides` are persisted as append-only, immutable audit records[cite: 1].
* **Frontend (Angular + TypeScript):**[cite: 1]
  * Use Standalone Components, Angular Signals for state management, and strict TypeScript typing (`strict: true`).

## 4. Domain Invariants Checklist
When generating or modifying scheduling and validation code, always verify:
1. Operators can only submit availability for services present in their active qualifications[cite: 1].
2. Every shift is strictly 12 hours unless explicitly configured otherwise by service type[cite: 1].
3. Mandatory rest (*stacco*) prevents adjacent shifts for the same operator across all services[cite: 1].
4. Night shifts per operator cannot exceed 10 per calendar month[cite: 1].
5. Consecutive shifts cannot exceed 7[cite: 1].
6. Any constraint bypass requires an explicit `HealthDirectionOverride` payload containing the administrator ID, reason, and target rule, triggering an audit event[cite: 1].

## 5. Workflow Expectations
* When asked to scaffold a feature:
  1. Verify or create the OpenSpec markdown specification first.
  2. Implement the Domain model and unit tests verifying invariants.
  3. Implement the Vertical Slice (Command/Query + Handler + Endpoint) and integration tests.

## 6. Quality & Security Gate

Every OpenSpec change MUST pass this gate, or document each non-passing item as allowed below, before it is finalized or archived. Run the checks in the order listed. Record each check in `openspec/changes/<change-name>/apply-report.md` with the command or tool, the result, and the date. Never mark a check as passed from memory or from an earlier run.

### 6.1 Build and test verification
- `dotnet build Sofia.slnx --configuration Release --no-incremental` MUST report `0` warnings and `0` errors.
- `dotnet test Sofia.slnx --configuration Release` MUST pass all unit, integration, and architecture tests (`tests/Modules/*` and `tests/Architecture.Tests`).

### 6.2 SonarQube Cloud (CLI + MCP)
Organization `giorgiotodeschini`, project key `giorgiotodeschini_sofia`. Requires the `dotnet-sonarscanner` global tool (12.1.0 verified) and the `SONAR_TOKEN` environment variable. Never print the token or write it to a tracked file.
1. Set a run-scoped results folder in the same shell session: `RUN_ID=$(date +%Y%m%d-%H%M%S)`. Steps 2 and 4 write to `TestResults/sonar-coverage/$RUN_ID`, so reports from earlier runs are never uploaded. Do not delete old folders as part of the gate.
2. `dotnet sonarscanner begin /k:"giorgiotodeschini_sofia" /o:"giorgiotodeschini" /d:sonar.token="$SONAR_TOKEN" /d:sonar.cs.opencover.reportsPaths="TestResults/sonar-coverage/$RUN_ID/**/coverage.opencover.xml"`
3. `dotnet build Sofia.slnx --configuration Release --no-incremental`
4. `dotnet test Sofia.slnx --configuration Release --no-build --results-directory "TestResults/sonar-coverage/$RUN_ID" --collect:"XPlat Code Coverage" -- DataCollectionRunSettings.DataCollectors.DataCollector.Configuration.Format=opencover`
5. `dotnet sonarscanner end /d:sonar.token="$SONAR_TOKEN"`
6. Through the SonarQube MCP server, record the Quality Gate status (`get_project_quality_gate_status`), the open issues (`search_sonar_issues_in_projects`, statuses `OPEN` and `CONFIRMED`), and the security hotspots to review (`search_security_hotspots`, status `TO_REVIEW`).
- Remediate every open blocking security or bug issue before the gate passes. Mark an issue fixed only after a scan confirms it.
- Do not accept or mark any issue as false positive without an explicit user request.
- The Quality Gate is `PASS` only when every condition passes. A failing `new_coverage` condition is handled by the coverage exception in 6.5.

### 6.3 Dependency checks
- `dotnet list package --vulnerable --include-transitive` MUST exit `0` and report no vulnerable packages (`dotnet list Sofia.slnx package --vulnerable --include-transitive` is equivalent).
- `npm audit` MUST be run in each directory that has a `package.json` once frontend packages exist. Until then it is not applicable and must be recorded as such.

### 6.4 Conditional scans
- **Trivy** (`trivy config <path>` for Dockerfiles and IaC, `trivy image <image>` for built images) MUST run when a change adds or modifies container, infrastructure-as-code, or artifact configuration. Trivy is not installed on the current development machine; a missing installation is an environment prerequisite that must be documented.
- **OWASP ZAP** DAST (baseline scan against the running API, for example `docker run --rm -t ghcr.io/zaproxy/zaproxy:stable zap-baseline.py -t <url>`) MUST run when a change affects API endpoints, authentication, authorization, or other security-sensitive behavior. Docker is available on the current development machine.
- A change that touches none of these areas records both scans as not required, with the reason.

### 6.5 Coverage exception (documented non-blocking item)
The SonarQube new-code coverage condition targets 80%. While it is below target, it is accepted as a non-blocking item only if the apply report records the actual value (for example `12.5%`), the 80% target, and the date. The value MUST be re-measured on each gate run. Remove the exception once the condition passes.

### 6.6 Archiving rule
`/opsx-archive` MUST NOT run for a change until every gate check in 6.1 to 6.4 passes, or each non-passing item is documented in the change's `apply-report.md` as an intentional non-blocking item or an environment prerequisite, with its reason. Missing gate evidence is treated as a failed check.