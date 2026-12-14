# identity-staff/access-control Specification

## Purpose
Defines the authentication and authorization rules of the Identity & Staff context: the `Operator` and `HealthDirector` roles, the password complexity policy, sign-in of active accounts, and optional account-level two-factor authentication.

## Requirements
### Requirement: System defines Operator and HealthDirector roles
The system SHALL define exactly two roles for the Identity & Staff context: `Operator` and `HealthDirector`. The `HealthDirector` role SHALL represent the Health Direction (administrator) authority. Every operator account SHALL hold the `Operator` role. The system SHALL NOT grant the `HealthDirector` role through operator registration or invitation activation.

#### Scenario: New operator receives the Operator role
- **WHEN** an operator account is registered
- **THEN** the account holds the `Operator` role
- **AND** the account does not hold the `HealthDirector` role

#### Scenario: Registration cannot grant HealthDirector
- **WHEN** a caller submits an operator registration that requests the `HealthDirector` role
- **THEN** the system rejects the request with a validation error
- **AND** no account is created

### Requirement: Service qualification management is restricted to HealthDirector
The system SHALL allow only callers holding the `HealthDirector` role to manage operational services and operator service qualifications. The system SHALL respond with an unauthenticated error to callers without a valid session and with a forbidden error to authenticated callers that lack the `HealthDirector` role.

#### Scenario: HealthDirector manages qualifications
- **WHEN** an authenticated `HealthDirector` calls a service qualification management operation
- **THEN** the system processes the operation

#### Scenario: Operator is forbidden from managing qualifications
- **WHEN** an authenticated caller holding only the `Operator` role calls a service qualification management operation
- **THEN** the system rejects the request as forbidden
- **AND** no qualification is changed

#### Scenario: Anonymous caller is unauthenticated
- **WHEN** a caller without a valid session calls a service qualification management operation
- **THEN** the system rejects the request as unauthenticated

### Requirement: Passwords satisfy the complexity policy
The system SHALL require every password it accepts for an operator account to be between 12 and 128 characters long and to contain at least one uppercase letter, one lowercase letter, one digit, and one non-alphanumeric character. The system SHALL reject a password that equals or contains the account's email address, ignoring letter case.

#### Scenario: Compliant password accepted
- **WHEN** a password of 14 characters containing uppercase, lowercase, digit, and symbol characters is submitted
- **THEN** the system accepts the password

#### Scenario: Password shorter than the minimum
- **WHEN** a password of 11 characters is submitted
- **THEN** the system rejects the password with a validation error identifying the `password` field

#### Scenario: Password missing a character class
- **WHEN** a password without any digit is submitted
- **THEN** the system rejects the password with a validation error identifying the `password` field

#### Scenario: Password containing the email address
- **WHEN** a password containing the account's email address is submitted
- **THEN** the system rejects the password with a validation error identifying the `password` field

### Requirement: Active operators sign in with email and password
The system SHALL allow an active operator account to sign in with its email address and password. The system SHALL reject sign-in for accounts that are pending activation, with the same generic error used for wrong credentials. The system SHALL lock an account for a configured period after a configured number of consecutive failed sign-in attempts.

#### Scenario: Successful sign-in
- **WHEN** an active operator submits the correct email and password
- **THEN** the system establishes an authenticated session for that operator

#### Scenario: Wrong password
- **WHEN** a caller submits an incorrect password for an active account
- **THEN** the system rejects the sign-in with a generic invalid-credentials error

#### Scenario: Pending account cannot sign in
- **WHEN** a caller submits the correct password for an account that is still pending activation
- **THEN** the system rejects the sign-in with the same generic invalid-credentials error

#### Scenario: Account locked after repeated failures
- **WHEN** the configured number of consecutive failed sign-in attempts is reached for an account
- **THEN** the system rejects further sign-in attempts for that account until the configured lockout period elapses

### Requirement: Operators may enable two-factor authentication
The system SHALL allow each active operator account to enable or disable two-factor authentication (2FA) for itself. The system SHALL NOT require 2FA for accounts that have not enabled it. When 2FA is enabled, the system SHALL require a valid second factor in addition to the password before it establishes a session.

#### Scenario: Operator enables 2FA
- **WHEN** an authenticated operator enables two-factor authentication on their own account
- **THEN** the system records 2FA as enabled for that account

#### Scenario: Sign-in requires second factor when enabled
- **WHEN** an operator with 2FA enabled submits a correct password but no valid second factor
- **THEN** the system does not establish a session

#### Scenario: 2FA is optional by default
- **WHEN** an operator account that has never enabled 2FA signs in with a correct password
- **THEN** the system establishes a session without requesting a second factor
