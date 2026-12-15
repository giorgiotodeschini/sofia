# identity-staff/database-credentials Specification

## Purpose
Defines how the Identity & Staff persistence layer obtains its database connection string, so that database credentials never live in the source repository and a missing credential is reported before any data access happens.

## Requirements
### Requirement: Database credentials are not stored in the repository
The system SHALL NOT contain a database password or other credential in any version-controlled configuration file or source file. The connection string SHALL be supplied at runtime through an environment variable or a secret store.

#### Scenario: Committed configuration has no password
- **WHEN** the version-controlled configuration files of the host are inspected
- **THEN** no file contains a database password value

#### Scenario: Credential supplied by environment
- **WHEN** the application starts with a connection string provided through its environment or secret store
- **THEN** the application uses that connection string to reach the database

### Requirement: Missing connection string fails fast
The system SHALL refuse to start the persistence layer when no connection string is configured, and SHALL report a configuration error that names the missing setting. The system SHALL NOT fall back to a built-in default credential.

#### Scenario: Application started without a connection string
- **WHEN** the application starts and no connection string is configured
- **THEN** the system stops before serving requests and reports a configuration error identifying the connection string setting

#### Scenario: Design-time tooling without a connection string
- **WHEN** a design-time schema command runs and no design-time connection string is set
- **THEN** the command fails with an error identifying the design-time connection string variable, and does not attempt a connection with a default credential
