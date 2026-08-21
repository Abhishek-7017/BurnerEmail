# BurnerEmail

BurnerEmail is a privacy-focused disposable and permanent email alias SaaS platform built with **.NET 9**, **ASP.NET Core**, **PostgreSQL**, **Redis**, **RabbitMQ**, and **Azure**.

The platform allows a user to create email aliases without exposing their real email address. Incoming messages are accepted by the platform, processed asynchronously, classified for spam/virus risk, stored when appropriate, and forwarded to the user's real inbox according to their forwarding rules.

---

## Table of Contents

- [What the Project Does](#what-the-project-does)
- [Core Architecture](#core-architecture)
- [Technology Stack](#technology-stack)
- [Solution Structure](#solution-structure)
- [How an Email Flows Through the System](#how-an-email-flows-through-the-system)
- [Authentication Flow](#authentication-flow)
- [Redis and Caching](#redis-and-caching)
- [RabbitMQ and Asynchronous Processing](#rabbitmq-and-asynchronous-processing)
- [Database](#database)
- [Security](#security)
- [API Design](#api-design)
- [Background Workers](#background-workers)
- [Storage](#storage)
- [Domain Model](#domain-model)
- [CQRS and MediatR](#cqrs-and-mediatr)
- [Clean Architecture Rules](#clean-architecture-rules)
- [Local Development](#local-development)
- [Production Architecture](#production-architecture)
- [Observability](#observability)
- [GDPR and Privacy](#gdpr-and-privacy)
- [Testing Strategy](#testing-strategy)
- [Development Roadmap](#development-roadmap)

---

## What the Project Does

The fundamental problem BurnerEmail solves is simple:

> A user should be able to receive email without giving a third party their real email address.

A user creates an address such as:

```text
shopping-7f42@burner.example.com
```

The sender sees only that alias.

When an email arrives:

```text
Sender
   |
   v
shopping-7f42@burner.example.com
   |
   v
BurnerEmail SMTP infrastructure
   |
   v
Email processing pipeline
   |
   +--> Virus scan
   |
   +--> Spam scan
   |
   +--> Classification
   |
   +--> Persistence
   |
   v
Forwarding rules
   |
   v
User's real inbox
```

The real destination address is never exposed to the sender.

---

# Core Architecture

BurnerEmail follows **Clean Architecture + Domain-Driven Design (DDD)**.

The dependency direction is strictly inward:

```text
                 +----------------------+
                 |      BurnerEmail     |
                 |         API          |
                 +----------+-----------+
                            |
                            v
                 +----------------------+
                 |    Application       |
                 | CQRS / Use Cases     |
                 +----------+-----------+
                            |
                            v
                 +----------------------+
                 |       Domain         |
                 | Entities / Rules     |
                 +----------------------+

Infrastructure implements Application/Domain interfaces:

                 +----------------------+
                 |   Infrastructure     |
                 | EF / Redis / RabbitMQ |
                 | SMTP / Azure / Auth   |
                 +----------------------+
```

The Domain layer has no dependency on Infrastructure, EF Core, Redis, RabbitMQ, ASP.NET Core, or Azure.

This keeps business rules independent from infrastructure technology.

---

# Technology Stack

| Area | Technology |
|---|---|
| Runtime | .NET 9 |
| API | ASP.NET Core Web API |
| Architecture | Clean Architecture + DDD |
| CQRS | MediatR |
| Validation | FluentValidation |
| ORM | Entity Framework Core |
| Database | PostgreSQL |
| Cache | Redis / Azure Cache for Redis |
| Messaging | RabbitMQ |
| Email | MailKit / MimeKit |
| SMTP Receiver | SmtpServer |
| Authentication | JWT RSA-256 |
| MFA | TOTP + backup codes |
| Password Hashing | ASP.NET-compatible secure password hashing |
| Object Storage | Azure Blob Storage |
| Secrets | Azure Key Vault |
| Logging | Serilog |
| Containers | Docker |
| Orchestration | Kubernetes / AKS |
| Edge | Cloudflare + Azure Application Gateway |
| Testing | xUnit + Testcontainers |

---

# Solution Structure

```text
BurnerEmail/
|
+-- src/
|   |
|   +-- BurnerEmail.Domain/
|   |   +-- Entities/
|   |   +-- ValueObjects/
|   |   +-- Enums/
|   |   +-- DomainEvents/
|   |   +-- Exceptions/
|   |   +-- Interfaces/
|   |   +-- Common/
|   |
|   +-- BurnerEmail.Application/
|   |   +-- Common/
|   |   |   +-- Behaviors/
|   |   |   +-- Exceptions/
|   |   |   +-- Interfaces/
|   |   |
|   |   +-- Features/
|   |       +-- Auth/
|   |       +-- Users/
|   |       +-- BurnerAddresses/
|   |       +-- Emails/
|   |       +-- ForwardingRules/
|   |       +-- Domains/
|   |       +-- Webhooks/
|   |       +-- ApiKeys/
|   |
|   +-- BurnerEmail.Infrastructure/
|   |   +-- Persistence/
|   |   +-- Caching/
|   |   +-- Messaging/
|   |   +-- Email/
|   |   +-- AntiAbuse/
|   |   +-- Storage/
|   |   +-- Dns/
|   |   +-- Auth/
|   |   +-- Webhooks/
|   |   +-- BackgroundJobs/
|   |
|   +-- BurnerEmail.Api/
|   |   +-- Controllers/
|   |   +-- Middleware/
|   |   +-- Filters/
|   |   +-- DTOs/
|   |   +-- Extensions/
|   |   +-- Program.cs
|   |
|   +-- BurnerEmail.SmtpServer/
|   +-- BurnerEmail.EmailProcessor/
|   +-- BurnerEmail.ForwardingEngine/
|   +-- BurnerEmail.Shared/
|
+-- tests/
|   +-- Domain.Tests/
|   +-- Application.Tests/
|   +-- Infrastructure.Tests/
|   +-- Api.Tests/
|   +-- Integration.Tests/
|
+-- docker/
+-- k8s/
+-- .github/
|   +-- workflows/
|
+-- BurnerEmail.sln
+-- Directory.Build.props
+-- Directory.Packages.props
+-- README.md
```

---

# How an Email Flows Through the System

Email processing is deliberately asynchronous.

The SMTP server should not perform expensive processing synchronously while the sender is waiting for an SMTP response.

## 1. SMTP connection

An external mail server connects to the BurnerEmail SMTP endpoint:

```text
smtp.burner.example.com:25
```

The SMTP service validates:

- SMTP protocol
- recipient domain
- recipient address
- basic message limits
- connection-level abuse controls

---

## 2. Message acceptance

The SMTP receiver stores the raw MIME message temporarily and publishes an `incoming.email` message to RabbitMQ.

```text
SMTP Server
     |
     v
RabbitMQ
     |
     +--> incoming.email
```

The SMTP server can then complete the SMTP transaction without waiting for the complete processing pipeline.

---

## 3. Email Processor

`BurnerEmail.EmailProcessor` consumes:

```text
incoming.email
```

The processor performs:

```text
Read message
    |
    v
Parse MIME
    |
    v
Validate recipient
    |
    v
Virus scanning
    |
    v
Spam scanning
    |
    v
Email classification
    |
    v
Persist metadata/content
    |
    v
Evaluate forwarding rules
    |
    v
Publish forward.email
```

---

## 4. Spam and virus processing

The system assigns a classification such as:

```text
Clean
Spam
Malicious
Suspicious
Blocked
Unknown
```

Messages identified as malicious are not forwarded.

Spam handling depends on the user's configuration and plan.

---

## 5. Forwarding

The forwarding engine consumes:

```text
forward.email
```

It reconstructs the outbound message and sends it to the user's real inbox.

Before sending, the message can undergo:

- header rewriting
- sender normalization
- tracking-header handling
- DKIM signing
- delivery policy checks

The recipient receives the email without the original sender learning the user's real address.

---

# Authentication Flow

Authentication uses:

```text
Short-lived JWT access token
+
Rotating refresh token
```

## Login

```text
POST /api/v1/auth/login
        |
        v
Validate credentials
        |
        v
Check account status
        |
        v
Check lockout
        |
        v
Check MFA
        |
        +---- MFA enabled ----> MFA challenge
        |
        v
Issue JWT + refresh token
```

The access token is short-lived, currently designed for approximately **15 minutes**.

The refresh token is stored in an **HttpOnly, Secure, SameSite=Strict cookie**.

---

## Refresh token rotation

When a refresh token is used:

```text
Refresh Token A
      |
      v
Validate
      |
      v
Revoke A
      |
      v
Create Refresh Token B
      |
      v
Issue new access token
```

Reusing a previously rotated refresh token can be treated as a token-theft signal and should invalidate the relevant session/token family.

---

## JWT

JWTs use RSA-256 signing.

Important claims include:

```text
sub
email
plan
jti
mfa_verified
scope
```

The `jti` is used to identify an individual access token.

---

# Redis and Caching

Redis is a distributed infrastructure component rather than a source of permanent business data.

Current responsibilities include:

- JWT blacklist
- MFA temporary state
- refresh-token state
- rate limiting
- hot-path caching
- short-lived verification state

Example key layout:

```text
blacklist:{jti}

mfa:{userId}

refresh:{tokenId}

user:{userId}

burners:{userId}

rate:{scope}:{identifier}:{window}
```

## JWT blacklist

When a user logs out, the JWT JTI is placed in Redis:

```text
blacklist:{jti} = 1
TTL = remaining JWT lifetime
```

The JWT authentication pipeline checks Redis before accepting the token.

Because the access token is short-lived, blacklist entries naturally expire.

---

## MFA setup

During MFA enrollment:

```text
Generate TOTP secret
        |
        v
Store temporarily in Redis
        |
        v
5-minute TTL
        |
        v
User confirms TOTP
        |
        v
Encrypt secret
        |
        v
Persist encrypted secret in PostgreSQL
        |
        v
Delete Redis entry
```

The permanent MFA secret is encrypted at rest using AES-256-GCM.

---

## Rate limiting

Redis enables rate limiting to work consistently across multiple API instances.

For example:

```text
                    +-- API instance 1
                    |
Client ---> Load Balancer
                    |
                    +-- API instance 2
                    |
                    +-- API instance 3
                           |
                           v
                         Redis
```

Without a shared store, each API instance could maintain a separate rate-limit counter.

---

# RabbitMQ and Asynchronous Processing

RabbitMQ decouples services.

The main message categories are:

```text
incoming.email
spam.scan
virus.scan
forward.email
notification
analytics
```

A typical message lifecycle is:

```text
SMTP Server
    |
    +--> incoming.email
             |
             v
       Email Processor
             |
             +--> spam.scan
             |
             +--> virus.scan
             |
             v
       Database
             |
             v
       forward.email
             |
             v
     Forwarding Engine
             |
             v
          SMTP
```

RabbitMQ provides:

- asynchronous processing
- retry handling
- backpressure
- service decoupling
- horizontal scaling
- dead-letter queues

Workers should be idempotent wherever possible because message delivery can be retried.

---

# Database

PostgreSQL is the system of record.

Core tables include:

```text
users
user_subscriptions
domains
burner_addresses
incoming_emails
email_attachments
email_logs
forwarding_rules
api_keys
webhooks
audit_logs
spam_reports
```

High-volume tables are designed for monthly partitioning.

For example:

```text
incoming_emails
    |
    +-- incoming_emails_2026_08
    +-- incoming_emails_2026_09
    +-- incoming_emails_2026_10
```

This makes retention and maintenance operations much easier at scale.

---

# Database Conventions

The project uses:

- UUID primary keys
- soft deletion
- UTC timestamps
- unique partial indexes
- check constraints
- foreign keys
- appropriate composite indexes
- monthly partitions for high-volume data

Soft-deleted records use:

```text
deleted_at IS NULL
```

for active records.

Ownership-sensitive queries should always include the authenticated user's ownership constraint.

---

# Security

Security is a core design requirement.

## Authentication

- RSA-256 JWT
- short access-token lifetime
- rotating refresh tokens
- refresh-token revocation
- JTI blacklist
- MFA
- backup codes

## Password security

Passwords are never stored directly.

Only password hashes are persisted.

Password reset tokens are stored as hashes rather than plaintext tokens.

---

## MFA

TOTP-based MFA is supported.

Sensitive actions require MFA when enabled:

```text
Change password
Disable MFA
Delete account
```

The API verifies:

```text
mfa_verified = true
```

before allowing protected operations.

---

## Authorization

Ownership checks intentionally return:

```text
404 Not Found
```

rather than:

```text
403 Forbidden
```

when a resource does not belong to the authenticated user.

This prevents attackers from using API responses to discover whether another user's resource exists.

---

## IP privacy

IP addresses returned through API responses are masked.

Example:

```text
203.0.113.42
```

becomes:

```text
203.0.113.xxx
```

---

# API Design

API version:

```text
/api/v1
```

Responses use a common envelope:

```json
{
  "data": {},
  "error": null,
  "meta": {}
}
```

Errors are centrally handled by middleware.

Typical mappings:

| Exception | HTTP |
|---|---:|
| ValidationException | 400 |
| UnauthorizedException | 401 |
| ForbiddenException | 403 |
| NotFoundException | 404 |
| ConflictException | 409 |
| AccountLockedException | 423 |
| BusinessRuleException | 422 |

---

# Authentication Endpoints

```text
POST /api/v1/auth/register
POST /api/v1/auth/login
POST /api/v1/auth/refresh
POST /api/v1/auth/logout

POST /api/v1/auth/mfa/enable
POST /api/v1/auth/mfa/disable

POST /api/v1/auth/password/reset
POST /api/v1/auth/password/confirm

GET  /api/v1/auth/sessions
```

---

# User Endpoints

```text
GET    /api/v1/users/me
PATCH  /api/v1/users/me

POST   /api/v1/users/me/change-password
POST   /api/v1/users/me/export
DELETE /api/v1/users/me
```

---

# Burner Addresses

The core business API is planned around:

```text
POST   /api/v1/burner-addresses
GET    /api/v1/burner-addresses
GET    /api/v1/burner-addresses/{id}
PATCH  /api/v1/burner-addresses/{id}
DELETE /api/v1/burner-addresses/{id}

POST   /api/v1/burner-addresses/{id}/pause
POST   /api/v1/burner-addresses/{id}/resume
```

---

# Background Workers

The system separates long-running processing from the HTTP API.

## BurnerEmail.SmtpServer

Responsibilities:

- accept SMTP connections
- validate recipients
- enforce SMTP limits
- persist raw message temporarily
- publish `incoming.email`

---

## BurnerEmail.EmailProcessor

Responsibilities:

- consume incoming messages
- parse MIME
- scan spam
- scan viruses
- classify email
- persist email metadata
- persist attachments
- evaluate forwarding rules
- publish forwarding jobs

---

## BurnerEmail.ForwardingEngine

Responsibilities:

- consume forwarding jobs
- construct outbound MIME
- apply forwarding headers
- DKIM-sign messages
- deliver via SMTP
- retry transient failures
- dead-letter permanent failures

---

# Storage

Large email payloads and attachments should not unnecessarily inflate PostgreSQL.

Azure Blob Storage is used for:

```text
Raw MIME messages
Attachments
GDPR export archives
```

PostgreSQL stores metadata and references.

Example:

```text
PostgreSQL
    |
    +-- email_id
    +-- sender
    +-- recipient
    +-- subject
    +-- classification
    +-- blob_key
             |
             v
       Azure Blob Storage
```

GDPR export URLs are generated as short-lived pre-signed URLs.

---

# Domain Model

The Domain layer contains business rules, not infrastructure concerns.

Important aggregates/entities include:

```text
User
BurnerAddress
Domain
IncomingEmail
ForwardingRule
ApiKey
Webhook
Subscription
```

Entities use behavior methods instead of public setters.

For example:

```csharp
burnerAddress.Expire();
burnerAddress.Pause();
burnerAddress.Resume();
```

rather than:

```csharp
burnerAddress.Status = ...
```

This keeps business invariants inside the domain model.

---

# Domain Events

Entities raise domain events internally.

Examples:

```text
UserRegisteredEvent
UserPasswordChangedEvent
UserSuspendedEvent
UserDeletedEvent
BurnerAddressExpiredEvent
```

Events are collected by the aggregate and dispatched through the EF Core save pipeline.

The intended flow is:

```text
Domain Entity
     |
     v
Raise Domain Event
     |
     v
EF Core SaveChanges
     |
     v
Domain Event Interceptor
     |
     v
Dispatch Event
```

This prevents application code from having to manually publish events after every mutation.

---

# CQRS and MediatR

Application features use CQRS.

Commands modify state:

```text
RegisterCommand
LoginCommand
ChangePasswordCommand
DeleteAccountCommand
CreateBurnerAddressCommand
```

Queries read state:

```text
GetProfileQuery
GetSessionsQuery
GetBurnerAddressesQuery
GetEmailQuery
```

Each request has a co-located validator.

Example:

```text
Features/
  BurnerAddresses/
    Commands/
      CreateBurnerAddress/
        CreateBurnerAddressCommand.cs
        CreateBurnerAddressValidator.cs
        CreateBurnerAddressHandler.cs
```

MediatR pipeline behaviors provide cross-cutting functionality:

```text
Request
   |
   v
ValidationBehavior
   |
   v
LoggingBehavior
   |
   v
Handler
```

---

# Clean Architecture Rules

The following rules should remain enforced.

## Domain

Domain may depend on nothing external.

It must not reference:

```text
EF Core
Redis
RabbitMQ
Azure
ASP.NET Core
MailKit
MediatR
```

---

## Application

Application depends only on Domain and application-level abstractions.

Interfaces belong in the layer that consumes them.

For example:

```text
Application
    |
    +-- ICacheService
    +-- ITokenService
    +-- IPasswordHasher
    +-- IBlobStorage
```

Infrastructure implements them.

---

## Infrastructure

Infrastructure contains implementations:

```text
ICacheService
     ^
     |
RedisCacheService
```

```text
IUserRepository
     ^
     |
UserRepository
```

```text
ITokenService
     ^
     |
JwtTokenService
```

---

## API

The API remains thin.

Controllers should:

- receive requests
- dispatch commands/queries
- return responses

Business rules belong in Domain/Application.

---

# Local Development

The recommended local infrastructure is Docker Compose.

Typical dependencies:

```text
PostgreSQL
Redis
RabbitMQ
```

Example topology:

```text
localhost:5432   PostgreSQL
localhost:6379   Redis
localhost:5672   RabbitMQ
```

The API and workers can then run from the .NET solution.

---

# Configuration

Configuration should be supplied through environment-specific configuration.

Development:

```text
appsettings.Development.json
dotnet user-secrets
environment variables
```

Production:

```text
Azure Key Vault
Managed Identity
Kubernetes Secrets where appropriate
environment variables
```

Sensitive values must never be committed to Git.

---

# Production Architecture

The production environment is designed around Azure + AKS.

```text
                       Internet
                          |
                          v
                     Cloudflare
                       WAF/DNS
                          |
                          v
                Azure Application Gateway
                          |
                          v
                    AKS Cluster
                          |
          +---------------+----------------+
          |               |                |
          v               v                v
       API Pods      Worker Pods       SMTP Pods
          |               |                |
          +---------------+----------------+
                          |
          +---------------+----------------+
          |               |                |
          v               v                v
     PostgreSQL         Redis           RabbitMQ
          |
          v
     Azure Blob
          |
          v
     Azure Key Vault
```

The API and workers are horizontally scalable.

---

# Scaling

The system is designed so that processing capacity can be increased independently.

For example, if incoming email volume increases:

```text
EmailProcessor replicas:
    2 -> 5 -> 10
```

RabbitMQ distributes messages across consumers.

Similarly, forwarding capacity can be scaled independently:

```text
ForwardingEngine:
    2 replicas
        |
        v
    10 replicas
```

This prevents the SMTP receiver from becoming coupled to downstream processing capacity.

---

# Reliability

Important reliability mechanisms include:

- RabbitMQ acknowledgements
- retries
- dead-letter queues
- idempotent consumers
- Redis connection retry policies
- database transactions
- optimistic concurrency where appropriate
- health checks
- Kubernetes restart policies
- horizontal scaling

A transient SMTP failure should not cause the incoming email to be lost.

Instead:

```text
Forward
   |
   +--> temporary failure
             |
             v
          Retry
             |
             v
          Retry
             |
             v
       Dead-letter queue
```

---

# Observability

Serilog provides structured application logging.

Every API request should have a correlation/request ID.

Security-sensitive actions are audited:

```text
Login
Logout
Password change
MFA enable
MFA disable
Account deletion
Data export
Account suspension
```

Health checks should cover critical dependencies:

```text
API
 |
 +-- PostgreSQL
 +-- Redis
 +-- RabbitMQ
 +-- Blob Storage
```

Metrics should eventually cover:

```text
Emails received
Emails processed
Emails rejected
Spam rate
Virus detection rate
Forwarding success rate
Forwarding latency
SMTP errors
Queue depth
API latency
Rate-limit rejections
Authentication failures
```

---

# GDPR and Privacy

Privacy is a primary product requirement.

Supported workflows include:

## Data export

```text
POST /api/v1/users/me/export
```

The system creates an export containing the user's data and returns a short-lived Blob Storage URL.

---

## Account deletion

```text
DELETE /api/v1/users/me
```

Deletion requires:

- password confirmation
- typed confirmation phrase
- MFA when enabled

The domain performs anonymization/deletion according to retention requirements.

---

# Data Retention

Email data is high-volume and should have explicit retention policies.

Partitioned tables allow old data to be retired efficiently.

Example:

```text
incoming_emails_2026_01
incoming_emails_2026_02
incoming_emails_2026_03
...
```

A background retention job can remove or archive expired partitions.

The retention policy should be configurable by plan and legal requirements rather than hard-coded into controllers.

---

# Testing Strategy

The test suite mirrors the architecture.

```text
tests/
|
+-- Domain.Tests
|
+-- Application.Tests
|
+-- Infrastructure.Tests
|
+-- Api.Tests
|
+-- Integration.Tests
```

## Unit tests

Domain tests verify business invariants:

```text
User lockout
Password reset
MFA state
Account deletion
Burner expiration
Forwarding rules
```

Application tests verify:

```text
Command handlers
Query handlers
Validation
Authorization
```

---

## Integration tests

Testcontainers should provide real temporary instances of:

```text
PostgreSQL
Redis
RabbitMQ
```

This avoids relying exclusively on mocks for infrastructure behavior.

A representative integration test should be able to execute:

```text
Create user
    |
Create burner address
    |
Send SMTP message
    |
RabbitMQ
    |
Email processor
    |
Forwarding engine
    |
Verify resulting state
```

---

# Development Roadmap

The major implementation sequence is:

```text
[x] Domain foundation
[x] User aggregate
[x] Authentication application layer
[x] User application layer
[x] API foundation
[x] Redis architecture
[ ] EF Core persistence
[ ] Infrastructure DI
[ ] JWT implementation
[ ] MFA implementation
[ ] Password hashing implementation
[ ] Redis concrete implementation
[ ] Burner Address CQRS
[ ] Burner Address API
[ ] Email CQRS
[ ] Forwarding Rules
[ ] Domain management
[ ] SMTP receiver
[ ] Email Processor
[ ] Forwarding Engine
[ ] RabbitMQ production configuration
[ ] Azure Blob integration
[ ] Docker Compose
[ ] Kubernetes/AKS
[ ] Integration tests
[ ] Production observability
```

---

# Engineering Conventions

The project follows these conventions consistently.

### Dependency injection

Use primary constructors:

```csharp
public sealed class ExampleHandler(
    IUserRepository users,
    IUnitOfWork unitOfWork)
{
}
```

### Classes

Concrete classes are sealed unless inheritance is intentional.

### Records

Commands, queries, requests, responses, and DTOs use records where appropriate.

### Domain entities

Use:

```text
private constructors
static Create()
behavior methods
encapsulated state
```

Avoid public setters.

### Validation

Use FluentValidation through the MediatR pipeline.

Do not duplicate validation in controllers.

### Authorization

Always scope resource queries to the current user.

Return `404` when the resource exists but belongs to another user.

### Security logging

Audit security-sensitive actions.

Never log:

```text
Passwords
JWTs
Refresh tokens
MFA secrets
Backup codes
Encryption keys
Raw authorization headers
```

---

# Project Philosophy

BurnerEmail is designed around four principles:

## 1. Privacy by design

The platform should minimize exposure of the user's real identity and mailbox address.

## 2. Asynchronous by default

Email processing should not be tied directly to HTTP or SMTP request latency.

## 3. Security at every boundary

Authentication, authorization, rate limiting, abuse detection, encryption, auditing, and secure defaults are treated as core functionality.

## 4. Scale horizontally

The API and workers should be stateless wherever practical so Kubernetes can add or remove replicas without changing application behavior.

---

# Current Status

The project has established the Domain, Application, and API foundations, including:

- User aggregate and domain events
- Authentication commands and queries
- MFA workflows
- Refresh-token rotation
- Password reset workflow
- GDPR account export/deletion
- API response/error model
- JWT claim helpers
- MFA authorization filter
- exception middleware
- API versioning
- Redis integration design

The next major implementation milestone is completing the Infrastructure layer, followed by the Burner Address vertical slice and the inbound email processing pipeline.

---

# License

License information should be added before public distribution.

For a production SaaS deployment, review all third-party licenses and Azure service terms before publishing or commercializing the project.
