# Project SOFIA
**System for Operational Flow & Intelligent Allocations**

[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![Angular](https://img.shields.io/badge/Angular-TypeScript-DD0031?logo=angular)](https://angular.io/)
[![PostgreSQL](https://img.shields.io/badge/PostgreSQL-Database-4169E1?logo=postgresql)](https://www.postgresql.org/)
[![License](https://img.shields.io/badge/License-Open%20Source-green.svg)](#license)

Project SOFIA is an open-source, enterprise-grade healthcare shift management and automatic roster allocation platform. Originally designed to model complex emergency medical service workflows (such as Croce Verde Padova), it is built with an agnostic domain core suitable for any public assistance organization, hospital department, or healthcare cooperative[cite: 1].

This repository serves as an architectural showcase demonstrating **Specification-Driven Development (SDD)** using OpenSpec, **Modular Monolith** design, **Vertical Slice Architecture**, and **Domain-Driven Design (DDD)**[cite: 1, 2].

---

## Architecture & Tech Stack

* **Backend:** .NET 10 Web API structured as a **Modular Monolith** with **Vertical Slices** and **DDD** tactical patterns in the core domain[cite: 1, 2].
* **Frontend:** Angular (TypeScript) featuring a reactive, type-safe scheduling interface[cite: 1, 2].
* **Database:** PostgreSQL for relational data integrity, shift constraints, and immutable audit trails[cite: 1, 2].
* **Methodology:** Specification-Driven Development (SDD) managed via `/openspec`[cite: 1].

### Bounded Contexts (Modules)

1. **`IdentityAndStaff`**: Operator (nurse) registry and service-specific qualifications/abilitations[cite: 1]. Operators can only submit availability for services they are explicitly qualified for[cite: 1].
2. **`ShiftManagement`**: Operational service configurations (24/7, 12h night/day, weekday-only excluding holidays) and monthly operator availability/preference collection[cite: 1].
3. **`SchedulingEngine`**: Automated monthly roster generation engine enforcing hard constraints, fairness balancing, and 2:1 over-booking rules[cite: 1].
4. **`AuditAndOverrides`**: Administrative override management for the Health Direction (emergency rule exceptions) backed by strict audit logging[cite: 1, 2].

---

## Domain Rules & Constraints

### Hard Constraints
* **Shift Duration:** Standard 12-hour shifts[cite: 1].
* **Mandatory Rest (*Regola dello Stacco*):** Mandatory rest period after every shift; no consecutive back-to-back shifts across any service[cite: 1].
* **Night Shift Cap:** Maximum of 10 night shifts per month per operator[cite: 1].
* **Continuity Limit:** Maximum of 7 consecutive shifts (interleaved with mandatory rest periods)[cite: 1].

### Fairness & Allocation Rules
* **Minimum Workload:** Target threshold of at least 6 shifts per month per operator (triggers a system warning if unmet due to insufficient availability)[cite: 1].
* **2:1 Over-Booking:** Availability collection and allocation logic accounts for a 2:1 ratio between submitted availabilities and assigned shifts[cite: 1].

### Overrides & Compliance
* **Emergency Powers:** The Health Direction (administrator) can authorize explicit overrides on **any** system constraint in emergency scenarios[cite: 1]. Every override is permanently recorded in the audit log[cite: 1, 2].

---

## Getting Started

### Prerequisites
* [.NET 10 SDK](https://dotnet.microsoft.com/download)[cite: 1]
* [Node.js & Angular CLI](https://angular.io/cli)[cite: 1]
* [PostgreSQL](https://www.postgresql.org/) (or Docker)[cite: 1]

### Database Setup

The `IdentityAndStaff` module stores its tables (ASP.NET Core Identity tables included) in the `staff` schema of a PostgreSQL database.

1. Restore the NuGet packages once from the repository root. The EF Core tools need the restored project assets:
   ```bash
   dotnet restore Sofia.slnx
   ```
2. Install the EF Core command-line tool once (its major version must match the .NET 10 runtime packages):
   ```bash
   dotnet tool install --global dotnet-ef --version 10.*
   ```
   Make sure `~/.dotnet/tools` is on your `PATH` so that `dotnet ef` resolves.
3. Point the design-time tools at your database. There is no default: set the variable to your own connection string (the placeholders below must be replaced; never commit real credentials):
   ```bash
   export SOFIA_DESIGN_TIME_CONNECTION_STRING="Host=localhost;Port=5432;Database=sofia;Username=<user>;Password=<password>"
   ```
4. Apply the migrations:
   ```bash
   dotnet ef database update --project src/Modules/IdentityAndStaff --startup-project src/Sofia.Api --context StaffDbContext
   ```

The running host reads its connection string from the `ConnectionStrings:Sofia` configuration key. Store it with user secrets so it stays out of the repository:

```bash
dotnet user-secrets set "ConnectionStrings:Sofia" "Host=localhost;Port=5432;Database=sofia;Username=<user>;Password=<password>" --project src/Sofia.Api
```

In production, provide the same key as the `ConnectionStrings__Sofia` environment variable. The host refuses to start without it.

### Identity & Staff Configuration

| Key | Default | Purpose |
|---|---|---|
| `ConnectionStrings:Sofia` | none (required) | PostgreSQL connection string for the host. Set it with user secrets or the environment, never in a committed file. |
| `Invitations:Lifetime` | `2.00:00:00` (48 hours) | Validity of an operator activation invitation. Must be greater than zero and at most 48 hours. Use the `d.hh:mm:ss` format: `"48:00:00"` is read as 48 days. |
| `Invitations:ActivationBaseUrl` | `http://localhost:4200/activate` | Base URL of the activation page; the token is appended as `?token=`. |
| `Bootstrap:HealthDirectorEmail` | empty (no seed) | When set, the first Health Direction account is created at startup if no HealthDirector exists. |
| `Bootstrap:FirstName`, `Bootstrap:LastName`, `Bootstrap:FiscalCode`, `Bootstrap:VatNumber` | empty | Profile of the seeded HealthDirector. Required when `Bootstrap:HealthDirectorEmail` is set. |

In the Development environment, invitation links are written to the application log instead of being emailed. Other environments need an email provider; until one is configured, issuing an invitation fails with an explicit error.

### Running the API

With the database migrated (see *Database Setup*), start the host:

```bash
# Connection string comes from user secrets (see Database Setup) or the ConnectionStrings__Sofia variable
dotnet run --project src/Sofia.Api
```

In the Development environment, activation links are written to the application log instead of being emailed.

The `http` launch profile listens on `http://localhost:5016`. To check that the host is up, request the root:

```bash
curl http://localhost:5016/
# Hello World!
```

### Identity & Staff API

| Method | Route | Access | Purpose |
|---|---|---|---|
| `POST` | `/api/staff/operators` | HealthDirector | Register an operator account (pending activation). |
| `POST` | `/api/staff/operators/{operatorId}/invitations` | HealthDirector | Issue an activation invitation (returns the activation link). |
| `POST` | `/api/staff/invitations/activate` | Anonymous | Activate an account with an invitation token and an initial password. |
| `POST` | `/api/staff/sessions` | Anonymous | Sign in with email and password. Returns `requiresTwoFactor` when 2FA is enabled. |
| `POST` | `/api/staff/sessions/two-factor` | Anonymous (after the password step) | Complete a sign-in with an authenticator code. |
| `POST` | `/api/staff/account/two-factor/setup` | Signed-in operator | Create the authenticator key for the caller's own account. |
| `POST` | `/api/staff/account/two-factor` | Signed-in operator | Enable 2FA on the caller's account with a valid authenticator code. |
| `POST` | `/api/staff/services` | HealthDirector | Register an operational service. |
| `POST` | `/api/staff/qualifications` | HealthDirector | Grant an operator a qualification for a service. |
| `DELETE` | `/api/staff/qualifications/{operatorId}/{serviceId}` | HealthDirector | Revoke an active qualification. |

Errors use RFC 9457 problem details with a stable `errorCode`: validation 400, unauthenticated 401, forbidden 403, not found 404, conflict 409. Sign-in and activation failures are deliberately generic.

Other bounded contexts read qualifications through the in-process contract `IdentityAndStaff.Contracts.IOperatorQualificationQuery`.

### Repository Structure
```text
sofia/
├── openspec/               # SDD specifications, domain rules, and config.yaml
├── src/
│   ├── Sofia.Api/          # Host entry point and API composition
│   └── Modules/            # Bounded Contexts (Vertical Slices + DDD)
│       ├── IdentityAndStaff/
│       ├── ShiftManagement/
│       ├── SchedulingEngine/
│       └── AuditAndOverrides/
├── client/                 # Angular frontend application
├── AGENTS.md               # AI Coding Assistant & SDD guidelines
└── README.md

### Architecture Tests

`tests/Architecture.Tests` enforces the architectural rules from `AGENTS.md` as xUnit tests. Run them with:

```bash
dotnet test tests/Architecture.Tests
```

The rules cover:

* **Bounded-context isolation:** code outside a module may reference only its `Contracts` namespace; the host (`Sofia.Api`) may also reference a module's root namespace.
* **Domain purity:** Domain code must not depend on EF Core, ASP.NET Core, Mediator, FluentValidation, or serialization and transport libraries.
* **No slice bypass:** endpoints and the host must not use `DbContext` or Identity managers, every endpoint dispatches through `IMediator`, and slices do not reference each other.
* **Conventions:** namespaces mirror folders, slices declare `<Slice>Command`, `<Slice>Handler`, and `<Slice>Endpoint`, and DDD building blocks follow their naming and type rules.

Accepted deviations are listed in code as documented exceptions (`DomainPurityRules.DocumentedExceptions`, `NamingConventionRules.SlicesWithoutValidator`, `SliceBypassRules.DocumentedExceptions`). Each carries a reason, and the test fails when an entry no longer matches real code, so remove entries when the underlying issue is fixed.

## Quality & Security Gate

Every OpenSpec change must pass the Quality & Security Gate in `AGENTS.md` (section 6) before it is finalized or archived. The commands below are the ones the gate runs. Record each result in the change's `apply-report.md`.

### Tools and environment

* **SonarScanner for .NET:** `dotnet tool install --global dotnet-sonarscanner` (verified with version 12.1.0).
* **`SONAR_TOKEN`:** a SonarQube Cloud token in the environment or in the gitignored `.env` file. Never commit it or print it.
* **Docker:** required for the conditional OWASP ZAP scan.
* **Trivy:** required for the conditional container and infrastructure scans. It is not installed on the current development machine.
* **npm:** required for `npm audit` once frontend packages exist.

### Build, test, and dependency checks

```bash
dotnet build Sofia.slnx --configuration Release --no-incremental
dotnet test Sofia.slnx --configuration Release
dotnet list package --vulnerable --include-transitive
```

### SonarQube Cloud analysis

Set a run-scoped results folder in the same shell session, so reports from earlier runs are never uploaded. Then run:

```bash
RUN_ID=$(date +%Y%m%d-%H%M%S)
dotnet sonarscanner begin /k:"giorgiotodeschini_sofia" /o:"giorgiotodeschini" /d:sonar.token="$SONAR_TOKEN" /d:sonar.cs.opencover.reportsPaths="TestResults/sonar-coverage/$RUN_ID/**/coverage.opencover.xml"
dotnet build Sofia.slnx --configuration Release --no-incremental
dotnet test Sofia.slnx --configuration Release --no-build --results-directory "TestResults/sonar-coverage/$RUN_ID" --collect:"XPlat Code Coverage" -- DataCollectionRunSettings.DataCollectors.DataCollector.Configuration.Format=opencover
dotnet sonarscanner end /d:sonar.token="$SONAR_TOKEN"
```

The Quality Gate status, open issues, and security hotspots are then checked through the SonarQube MCP server.

### Conditional scans

Run these only when a change touches the matching area:

```bash
# Trivy: Dockerfiles and infrastructure-as-code (not yet run on this machine; Trivy is not installed)
trivy config .
# OWASP ZAP baseline scan of a running API (image not pulled during the gate setup; replace the URL)
docker run --rm -t ghcr.io/zaproxy/zaproxy:stable zap-baseline.py -t http://localhost:5016
```