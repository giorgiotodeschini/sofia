# Tasks

## 1. Verify tooling prerequisites

- [x] 1.1 Confirm `dotnet sonarscanner` is installed (`dotnet sonarscanner --version`), run `dotnet sonarscanner begin --help`, and record the verified scanner version and the exact flags for project key, organization, token, and coverage report paths in `openspec/changes/add-quality-security-gate/apply-report.md`
- [x] 1.2 Run `dotnet list package --vulnerable --include-transitive` against `Sofia.slnx` and record its exit code and output summary in the apply report
- [x] 1.3 Check Trivy (`trivy --version`) and Docker (`docker --version`) availability and record each as present or as an environment prerequisite with its reason in the apply report

## 2. Write the gate into AGENTS.md

- [x] 2.1 Add a "Quality & Security Gate" section to `AGENTS.md` covering build and test verification, the SonarQube Cloud sequence with the verified flags from 1.1, and the MCP query and triage rules; verify every command in the section matches the apply report entries from group 1
- [x] 2.2 Add the dependency and security checks to that section (vulnerable package check, `npm audit` once frontend packages exist, Trivy and ZAP trigger conditions); verify each trigger condition matches the spec wording for the dependency and scan requirements
- [x] 2.3 Add the archiving rule and the apply-report evidence format (check, command or tool, result, date) to that section, including the coverage exception (actual value and 80% target documented); verify with `rg -n "Quality & Security Gate|archive|apply-report" AGENTS.md` that the rule and format are present
- [x] 2.4 Verify the new section is in English and does not contradict existing sections of `AGENTS.md` (Core Directives, Domain Invariants, Workflow Expectations); record the check in the apply report

## 3. Summarize the gate in openspec/config.yaml

- [x] 3.1 Add a concise gate summary to the `context` field of `openspec/config.yaml` that points to `AGENTS.md` and lists the four gate checks; verify that `python3 -c "import yaml,sys; yaml.safe_load(open('openspec/config.yaml'))"` succeeds and that `openspec context --json` still reports the root
- [x] 3.2 Verify the `context` field remains at most 51,200 bytes in UTF-8 (`python3 -c "import yaml; print(len(yaml.safe_load(open('openspec/config.yaml'))['context'].encode()))"`)

## 4. Document commands and prerequisites in README.md

- [x] 4.1 Add the gate commands (`dotnet sonarscanner` sequence, `dotnet list package --vulnerable --include-transitive`, Trivy and ZAP usage when triggered) and the environment prerequisites (`SONAR_TOKEN` in `.env` or the environment, scanner tool, Docker) to `README.md`; verify each documented command runs as written or is explicitly marked as a prerequisite that is not installed on this machine

## 5. Run the gate on this change

- [x] 5.1 Run `dotnet test Sofia.slnx --configuration Release` and record build warnings and test totals in the apply report; verify the build reports 0 warnings and all tests pass
- [x] 5.2 Run the SonarQube sequence (`begin`, build and test with coverage, `end`) for `giorgiotodeschini` / `giorgiotodeschini_sofia` and record the Quality Gate status; verify the status is recorded in the apply report
- [x] 5.3 Record the new-code coverage value against the 80% target as a documented non-blocking item in the apply report; verify the report contains the actual value and the 80% target
- [x] 5.4 Query open issues and security hotspots through the SonarQube MCP server and record the results; verify that no open blocking security or bug issue remains, or that each one is remediated
- [x] 5.5 Record the Trivy and ZAP decisions for this change (not required, with the reason, since no container, IaC, or API configuration is touched) and `npm audit` (not applicable until frontend packages exist) in the apply report; verify all four decisions are present

## Workflow follow-up

- Mark the gate complete only after the apply report lists every check with its command, result, and date.
- Archive the change with `/opsx-archive` only after the archiving rule in `AGENTS.md` is satisfied.
