# identity-staff/operator-invitations Specification

## Purpose
Defines the invitation-only onboarding of operators: how the Health Direction issues time-bounded activation links, how an operator sets an initial password, and how the account becomes active without a separate email verification step.

## Requirements
### Requirement: Health Direction issues time-bounded invitations
The system SHALL allow a `HealthDirector` to issue an activation invitation for an operator account that is pending activation. Each invitation SHALL contain a cryptographically random, single-use token and SHALL expire after a configured lifetime. The configured lifetime SHALL NOT exceed 48 hours. The system SHALL reject a configured lifetime that is zero, negative, or greater than 48 hours.

#### Scenario: Invitation issued for a pending operator
- **WHEN** a `HealthDirector` requests an invitation for a pending operator account
- **THEN** the system generates a single-use activation token
- **AND** the token expires after the configured lifetime, which is at most 48 hours
- **AND** the system makes the activation link available for delivery to the operator's registered email address

#### Scenario: Configured lifetime above the maximum
- **WHEN** the system starts with an invitation lifetime configured to 72 hours
- **THEN** the system refuses to start with a configuration error identifying the invitation lifetime

#### Scenario: Invitation rejected for an active account
- **WHEN** a `HealthDirector` requests an invitation for an operator account that is already active
- **THEN** the system rejects the request with a conflict error
- **AND** no token is generated

### Requirement: Re-issuing an invitation invalidates earlier tokens
The system SHALL invalidate every previously issued, unused invitation token for an operator account when a new invitation is issued for that account.

#### Scenario: Newer invitation supersedes older one
- **WHEN** a `HealthDirector` issues a second invitation for an operator who has an unused earlier invitation
- **THEN** the earlier invitation token is rejected if the operator uses it
- **AND** only the newer token can activate the account

### Requirement: Invitation tokens are stored without plain text
The system SHALL NOT store invitation tokens in plain text. The system SHALL present an invitation token only in the activation link delivered to the operator and in the immediate response to the issuing request.

#### Scenario: Token is not recoverable from storage
- **WHEN** an invitation has been issued
- **THEN** a read of the stored invitation data does not reveal the usable token value

### Requirement: Operator activates the account by setting an initial password
The system SHALL allow an anonymous caller who presents a valid, unused, unexpired invitation token to set an initial password for the associated operator account. The system SHALL activate the account when the password satisfies the password policy defined by `identity-staff/access-control`. The system SHALL mark the invitation token as used upon successful activation.

#### Scenario: Successful activation
- **WHEN** an operator submits a valid, unexpired invitation token with a password that satisfies the policy
- **THEN** the system sets that password on the operator account
- **AND** the account becomes active
- **AND** the invitation token can no longer be used

#### Scenario: Email verification is not required
- **WHEN** an operator activates an account through a valid invitation
- **THEN** the system treats the account's email address as verified
- **AND** the system does not send an email verification challenge

#### Scenario: Activation rejected by password policy
- **WHEN** an operator submits a valid invitation token with a password that violates the password policy
- **THEN** the system rejects the request with a validation error identifying the `password` field
- **AND** the account remains pending activation
- **AND** the invitation token remains usable

### Requirement: Expired or used invitation tokens are rejected
The system SHALL reject any activation attempt whose invitation token is expired, already used, invalidated, or unknown. The system SHALL return the same generic error for each of these cases so that the response does not disclose the token's state.

#### Scenario: Expired token
- **WHEN** an operator submits an invitation token after its expiry time
- **THEN** the system rejects the request with a generic invalid-invitation error
- **AND** the account remains pending activation

#### Scenario: Token reuse
- **WHEN** an operator submits an invitation token that was already used to activate the account
- **THEN** the system rejects the request with the same generic invalid-invitation error

#### Scenario: Unknown token
- **WHEN** a caller submits a token that does not match any invitation
- **THEN** the system rejects the request with the same generic invalid-invitation error
