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