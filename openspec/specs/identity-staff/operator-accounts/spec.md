# identity-staff/operator-accounts Specification

## Purpose
Defines the operator registry of the Identity & Staff context: how freelance healthcare operators are registered by the Health Direction, which personal and fiscal data each operator account must carry, and the uniqueness rules that keep each operator identifiable.

## Requirements
### Requirement: Health Direction registers operator accounts
The system SHALL allow a user with the `HealthDirector` role to create an operator account by providing the operator's personal details and email address. The system SHALL assign the new account a globally unique identifier of type `Guid`. A newly created account SHALL remain pending activation until the operator completes the invitation flow.

#### Scenario: Health Direction creates an operator account
- **WHEN** a `HealthDirector` submits a valid operator registration with first name, last name, fiscal code, VAT number, and email
- **THEN** the system creates the operator account with a new `Guid` identifier
- **AND** the account is in the pending-activation state
- **AND** the system returns the new operator identifier

#### Scenario: Registration rejected for insufficient role
- **WHEN** a user without the `HealthDirector` role submits an operator registration
- **THEN** the system rejects the request as forbidden
- **AND** no operator account is created

### Requirement: Operator account requires complete personal data
The system SHALL require each operator account to contain a first name, a last name, a Fiscal Code (Codice Fiscale), a VAT Number (Partita IVA), and an email address. The system SHALL reject a registration that omits any of these values or that contains a value that is blank after trimming whitespace.

#### Scenario: Registration with a missing field
- **WHEN** a `HealthDirector` submits an operator registration without a last name
- **THEN** the system rejects the request with a validation error identifying the `lastName` field
- **AND** no operator account is created

#### Scenario: Registration with a blank field
- **WHEN** a `HealthDirector` submits an operator registration whose first name contains only whitespace
- **THEN** the system rejects the request with a validation error identifying the `firstName` field

### Requirement: Fiscal Code format is validated
The system SHALL accept a Fiscal Code only when it consists of exactly 16 characters, using letters A-Z and digits 0-9 in the Italian Codice Fiscale layout, normalized to uppercase before storage. The system SHALL reject any other value with a validation error.

#### Scenario: Valid Fiscal Code is normalized
- **WHEN** a `HealthDirector` submits a registration with fiscal code `rssmra80a01f205z` in lowercase
- **THEN** the system stores the fiscal code as `RSSMRA80A01F205Z`

#### Scenario: Malformed Fiscal Code is rejected
- **WHEN** a `HealthDirector` submits a registration with a fiscal code of 15 characters
- **THEN** the system rejects the request with a validation error identifying the `fiscalCode` field

### Requirement: VAT Number format is validated
The system SHALL accept a VAT Number (Partita IVA) only when it consists of exactly 11 digits. The system SHALL reject any other value with a validation error.

#### Scenario: Valid VAT Number is accepted
- **WHEN** a `HealthDirector` submits a registration with VAT number `01234567890`
- **THEN** the system stores the VAT number as `01234567890`

#### Scenario: Non-numeric VAT Number is rejected
- **WHEN** a `HealthDirector` submits a registration with VAT number `IT01234567890`
- **THEN** the system rejects the request with a validation error identifying the `vatNumber` field

### Requirement: Operator identity attributes are unique
The system SHALL ensure that each email address, each Fiscal Code, and each VAT Number belongs to at most one operator account. The system SHALL reject a registration that duplicates an existing value, without revealing which other account holds the value.

#### Scenario: Duplicate email is rejected
- **WHEN** a `HealthDirector` submits a registration with an email address already used by another operator account
- **THEN** the system rejects the request with a conflict error
- **AND** no operator account is created

#### Scenario: Duplicate Fiscal Code is rejected
- **WHEN** a `HealthDirector` submits a registration with a Fiscal Code already stored for another operator
- **THEN** the system rejects the request with a conflict error

#### Scenario: Duplicate VAT Number is rejected
- **WHEN** a `HealthDirector` submits a registration with a VAT Number already stored for another operator
- **THEN** the system rejects the request with a conflict error
