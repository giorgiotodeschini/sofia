# identity-staff/service-qualifications Specification

## Purpose
Defines operational services as referenced by the Identity & Staff context and the qualifications (abilitations) that authorize specific operators to work on specific services. Only the Health Direction manages these qualifications, and other contexts rely on them to decide which operators may submit availability for a service.

## Requirements
### Requirement: Operational services are identified and unique
The system SHALL maintain operational services, each identified by a strongly-typed `ServiceId` of type `Guid` and carrying a non-blank name. The system SHALL allow a `HealthDirector` to register a service and SHALL reject a service whose name duplicates an existing service name, ignoring letter case.

#### Scenario: Health Direction registers a service
- **WHEN** a `HealthDirector` registers a service named `Padova Suem 1`
- **THEN** the system creates the service with a new `ServiceId`
- **AND** the system returns the new `ServiceId`

#### Scenario: Duplicate service name rejected
- **WHEN** a `HealthDirector` registers a service whose name matches an existing service ignoring case
- **THEN** the system rejects the request with a conflict error
- **AND** no service is created

### Requirement: Health Direction grants a service qualification
The system SHALL allow a `HealthDirector` to grant an operator a qualification for a service. Each operator-service pair SHALL have at most one active qualification. The system SHALL record the identifier of the granting `HealthDirector` and the time of the grant with the qualification.

#### Scenario: Qualification granted
- **WHEN** a `HealthDirector` grants operator `O` a qualification for service `S`
- **THEN** the system records an active qualification linking `O` and `S`
- **AND** the record contains the granting `HealthDirector` identifier and the grant time

#### Scenario: Duplicate qualification rejected
- **WHEN** a `HealthDirector` grants a qualification that is already active for the same operator and service
- **THEN** the system rejects the request with a conflict error
- **AND** the existing qualification is unchanged

#### Scenario: Unknown operator or service
- **WHEN** a `HealthDirector` grants a qualification referencing an operator or service that does not exist
- **THEN** the system rejects the request with a not-found error
- **AND** no qualification is recorded

### Requirement: Health Direction revokes a service qualification
The system SHALL allow a `HealthDirector` to revoke an active qualification. A revoked qualification SHALL no longer authorize the operator for that service. The system SHALL keep the revoked record for traceability and SHALL record the identifier of the revoking `HealthDirector` and the revocation time.

#### Scenario: Qualification revoked
- **WHEN** a `HealthDirector` revokes an active qualification of operator `O` for service `S`
- **THEN** the qualification is no longer active
- **AND** the system records the revoking `HealthDirector` identifier and the revocation time

#### Scenario: Revoking a missing qualification
- **WHEN** a `HealthDirector` revokes a qualification that is not active
- **THEN** the system rejects the request with a not-found error

### Requirement: Qualification status is queryable by other contexts
The system SHALL expose, through a public contract, whether a given operator currently holds an active qualification for a given service. The system SHALL answer with a negative result for operators or services that do not exist, rather than with an error.

#### Scenario: Qualified operator
- **WHEN** another context asks whether operator `O` is qualified for service `S`, and `O` holds an active qualification for `S`
- **THEN** the system answers that `O` is qualified for `S`

#### Scenario: Revoked qualification
- **WHEN** another context asks whether operator `O` is qualified for service `S` after the qualification was revoked
- **THEN** the system answers that `O` is not qualified for `S`

#### Scenario: Unknown operator
- **WHEN** another context asks about an operator identifier that does not exist
- **THEN** the system answers that the operator is not qualified for the service

### Requirement: Qualification management requires HealthDirector authority
The system SHALL apply the `HealthDirector`-only access rule defined in `identity-staff/access-control` to every operation that registers services, grants qualifications, or revokes qualifications.

#### Scenario: Operator attempts to grant a qualification
- **WHEN** an authenticated caller holding only the `Operator` role attempts to grant a qualification
- **THEN** the system rejects the request as forbidden
- **AND** no qualification is recorded
