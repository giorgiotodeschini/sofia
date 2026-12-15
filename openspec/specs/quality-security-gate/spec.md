# quality-security-gate Specification

## Purpose

Defines the deterministic Quality & Security Gate that every OpenSpec change in Project SOFIA must pass, or explicitly document exceptions for, before it is finalized or archived. It makes build, test, static analysis, dependency, and security checks repeatable and their results recorded.

## Requirements

### Requirement: Gate applies before finalization or archiving
The system SHALL require every OpenSpec change to pass the Quality & Security Gate before the change is finalized or archived. The gate SHALL consist of the build and test verification, SonarQube Cloud analysis, dependency and security checks, and the archiving rule defined by this capability.

#### Scenario: Change without gate evidence is not archived
- **WHEN** archiving is requested for a change that has no recorded gate evidence
- **THEN** the archive is refused and the missing gate checks are reported

### Requirement: Build and test verification
The gate SHALL require a Release build with zero warnings and a passing run of all unit, integration, and architecture tests through `dotnet test Sofia.slnx --configuration Release`.

#### Scenario: Build with warnings fails the gate
- **WHEN** the Release build reports one or more warnings
- **THEN** the build verification check fails

#### Scenario: Failing test fails the gate
- **WHEN** any unit, integration, or architecture test fails
- **THEN** the build verification check fails

#### Scenario: Clean build and passing tests pass the gate
- **WHEN** the Release build reports zero warnings and all tests pass
- **THEN** the build verification check passes

### Requirement: SonarQube Cloud analysis is performed and recorded
The gate SHALL run a SonarQube Cloud analysis of organization `giorgiotodeschini` and project `giorgiotodeschini_sofia` using the sequence `dotnet sonarscanner begin`, a build and test run that produces coverage, and `dotnet sonarscanner end`. The gate SHALL record the resulting Quality Gate status.

#### Scenario: Analysis completed and status recorded
- **WHEN** the SonarQube analysis sequence completes
- **THEN** the Quality Gate status for `giorgiotodeschini_sofia` is recorded in the change's apply report

#### Scenario: Analysis not run
- **WHEN** the SonarQube analysis sequence has not been run for the change
- **THEN** the SonarQube check is treated as not passed

### Requirement: Open SonarQube issues and hotspots are triaged
The gate SHALL query open issues and security hotspots through the SonarQube MCP server. Blocking security and bug issues SHALL be remediated before the gate passes. Accepting or marking an issue as false positive SHALL require an explicit user request.

#### Scenario: Blocking security issue remains open
- **WHEN** an open blocking security or bug issue remains after the change is finalized
- **THEN** the SonarQube check does not pass

#### Scenario: Issue status is not changed without request
- **WHEN** an issue is not fixed by the change
- **THEN** its status remains unchanged unless the user explicitly requests an accept or false-positive status

### Requirement: Coverage status is reported against its target
The gate SHALL report the current new-code coverage value against the 80% target of the SonarQube Quality Gate condition. While the coverage value is below target, the coverage condition SHALL NOT block the gate only if the apply report documents the actual value and the target.

#### Scenario: Coverage below target is documented
- **WHEN** the new-code coverage is below 80% and the apply report records the actual value and the 80% target
- **THEN** the coverage condition is accepted as a documented non-blocking item

#### Scenario: Coverage below target is not documented
- **WHEN** the new-code coverage is below 80% and the apply report does not record it
- **THEN** the SonarQube check does not pass

### Requirement: Vulnerable packages are checked
The gate SHALL check for vulnerable .NET packages with `dotnet list package --vulnerable --include-transitive`. Once frontend packages exist, the gate SHALL also run `npm audit`.

#### Scenario: Known vulnerable package fails the gate
- **WHEN** the vulnerability check reports a vulnerable package
- **THEN** the dependency check fails unless the package is documented as an accepted, non-blocking item with its reason

#### Scenario: Frontend audit applies once frontend packages exist
- **WHEN** frontend packages are present in the repository
- **THEN** `npm audit` is run as part of the dependency check

### Requirement: Container and infrastructure scans run when touched
The gate SHALL run Trivy scans whenever container, infrastructure-as-code, or artifact configuration is added or changed by the change.

#### Scenario: Container configuration changed
- **WHEN** a change adds or modifies container or infrastructure configuration
- **THEN** a Trivy scan is run and its result is recorded

#### Scenario: No such configuration changed
- **WHEN** a change touches no container, infrastructure-as-code, or artifact configuration
- **THEN** the Trivy scan is not required

### Requirement: Dynamic security testing runs for sensitive changes
The gate SHALL run OWASP ZAP DAST checks whenever a change affects API endpoints, authentication, authorization, or other security-sensitive behavior.

#### Scenario: API or authentication change
- **WHEN** a change affects an API endpoint or authentication behavior
- **THEN** OWASP ZAP DAST checks are run and their result is recorded

### Requirement: Archiving requires passing gates or documented exceptions
The system SHALL refuse to archive a change until every gate check passes or each non-passing item is documented in the change's apply report as an intentional non-blocking item or an environment prerequisite, with its reason.

#### Scenario: Failing check blocks archiving
- **WHEN** a gate check has failed and is not documented as an exception
- **THEN** archiving is refused

#### Scenario: Documented exception allows archiving
- **WHEN** every non-passing gate item is documented in the apply report with its reason
- **THEN** archiving is permitted

### Requirement: Gate evidence is recorded in the apply report
The gate SHALL record, for each check, the command or tool used, the result, and the date, in the change's apply report.

#### Scenario: Evidence recorded for each check
- **WHEN** the gate is run for a change
- **THEN** the apply report lists each check with its command or tool, its result, and its date
