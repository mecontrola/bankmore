# 01 - Project Overview

[← Back to Index](README.md) | [Next: Architecture →](02-ARCHITECTURE.md)

---

## 📑 Table of Contents

1. [Project Context](#project-context)
2. [Objectives](#objectives)
3. [Core Features](#core-features)
4. [Technology Stack](#technology-stack)
5. [Critical Requirements](#critical-requirements)
6. [Timeline and Milestones](#timeline-and-milestones)

---

## 🎯 Project Context

### About BankMore

BankMore is a digital fintech developing a banking platform based on microservices architecture, focusing on scalability, security, and resilience.

### Business Challenge

Ana, founder of BankMore, contracted a development team to create a platform with:
- Robust microservices architecture
- High scalability and availability
- Enterprise-grade security
- Full compliance with data protection regulations

### Project Scope

**Initial System Features:**
1. User registration and authentication
2. Current account transactions (deposits and withdrawals)
3. Transfers between accounts of the same institution
4. Balance inquiry
5. Automated fee management

---

## 🎯 Objectives

### Primary Objectives
- Create a robust and scalable microservices architecture
- Implement core banking features (current account, transfers, fees)
- Ensure high availability and resilience
- Follow enterprise development standards

### Compliance and Governance
- **Ensure compliance with LGPD and international data protection regulations**
- **Implement RESTful APIs with HATEOAS and HAL for navigability**
- **Establish complete traceability through structured logging**
- **Implement comprehensive audit of all sensitive operations**

---

## 🚀 Core Features

### 1. Current Account Management

**Features:**
- Account creation with CPF validation
- User authentication (JWT)
- Account activation/deactivation
- Balance inquiry
- Transaction history

**Business Rules:**
- Unique CPF per account
- Automatic account number generation (format: XXXX-XXXXX)
- Inactive accounts cannot perform operations
- Strong password requirement

### 2. Account Transactions

**Features:**
- Deposits (Credits)
- Withdrawals (Debits)
- Real-time balance calculation

**Business Rules:**
- Only positive values allowed
- Debits only on own account
- Credits allowed on any active account
- Idempotency for all operations

### 3. Transfers

**Features:**
- Inter-account transfers
- Automatic fee calculation
- Transaction rollback on failure

**Business Rules:**
- Sufficient balance verification
- Debit + Credit orchestration
- Automatic rollback if credit fails
- Event publication for fee processing

### 4. Fee Management

**Features:**
- Automatic fee calculation
- Asynchronous processing via Kafka
- Automatic fee debiting

**Business Rules:**
- Fixed fee per transfer (configurable)
- Asynchronous processing
- Fee debited from source account

---

## 🛠️ Technology Stack

### Backend Framework
| Technology | Version | Purpose |
|------------|---------|---------|
| .NET | 9.0 | Main framework |
| C# | 12.0 | Programming language |
| ASP.NET Core | 9.0 | Web API framework |

### Data Persistence
| Technology | Version | Purpose |
|------------|---------|---------|
| SQLite | 3.x | Database (dev/production) |
| Oracle | 19c+ | Database (production alternative) |
| EF Core | 9.0 | ORM for Commands (writes) |
| Dapper | 2.1+ | Micro-ORM for Queries (reads) |

### Messaging and Caching
| Technology | Version | Purpose |
|------------|---------|---------|
| Apache Kafka | 3.6+ | Event streaming |
| Redis | 7.2+ | Distributed caching |

### Security
| Technology | Version | Purpose |
|------------|---------|---------|
| Konscious.Security.Cryptography | 3.0+ | Argon2id password hashing |
| System.IdentityModel.Tokens.Jwt | 7.0+ | JWT generation and validation |

### Logging and Observability
| Technology | Version | Purpose |
|------------|---------|---------|
| Serilog | 3.1+ | Structured logging |
| Serilog.AspNetCore | 8.0+ | ASP.NET Core integration |
| Serilog.Sinks.Console | 5.0+ | Console output |
| Serilog.Sinks.File | 5.0+ | File output |
| Serilog.Sinks.Seq | 7.0+ | Log aggregation (optional) |

### Audit
| Technology | Version | Purpose |
|------------|---------|---------|
| Audit.NET | 25.0+ | Audit framework |
| Audit.EntityFramework.Core | 25.0+ | EF Core audit integration |

### Testing
| Technology | Version | Purpose |
|------------|---------|---------|
| xUnit | 2.6+ | Test framework |
| FluentAssertions | 6.12+ | Fluent assertions |
| Moq | 4.20+ | Mocking framework |
| Testcontainers | 3.7+ | Integration testing |

### Infrastructure
| Technology | Version | Purpose |
|------------|---------|---------|
| Docker | 24+ | Containerization |
| Docker Compose | 2.23+ | Local orchestration |
| Docker Swarm | - | Cluster orchestration |

---

## ⚡ Critical Requirements

### 1. Data Protection (LGPD/GDPR)
- ✅ Explicit consent for data collection
- ✅ Right to erasure (data deletion)
- ✅ Data portability
- ✅ Data minimization
- ✅ Encryption of sensitive data at rest and in transit
- ✅ Personal data access logs
- ✅ Data anonymization when possible

**See:** [06-COMPLIANCE-LGPD.md](06-COMPLIANCE-LGPD.md)

### 2. RESTful + HATEOAS + HAL APIs
- ✅ Well-defined and versioned resources
- ✅ Hypermedia links in all responses
- ✅ HAL (Hypertext Application Language) format
- ✅ Self-describing APIs
- ✅ Resource navigability

**See:** [04-API-SPECIFICATIONS.md](04-API-SPECIFICATIONS.md)

### 3. CQRS Responsibility Segregation
- ✅ **Commands:** EF Core for write operations (ACID transactions)
- ✅ **Queries:** Dapper for read operations (optimized performance)
- ✅ Separate read and write models

**See:** [02-ARCHITECTURE.md](02-ARCHITECTURE.md#cqrs)

### 4. Logging and Observability
- ✅ Serilog for structured logging
- ✅ Correlation ID in all requests
- ✅ Appropriate log levels
- ✅ JSON formatted logs
- ✅ Exception tracking with full stack trace
- ✅ Performance metrics

**See:** [07-LOGGING.md](07-LOGGING.md)

### 5. Audit Trail
- ✅ Recording of all write operations
- ✅ Immutable audit trail
- ✅ Audit information: Who, What, When, Where, How
- ✅ Audit log retention for legal period (7 years)
- ✅ Digital signature of audit records

**See:** [08-AUDIT.md](08-AUDIT.md)

### 6. Security
- ✅ JWT authentication (1h access token, 3-day refresh token)
- ✅ Argon2id password hashing
- ✅ CORS configuration
- ✅ Input validation and sanitization
- ✅ Idempotency for all write operations
- ✅ Rate limiting

**See:** [05-SECURITY.md](05-SECURITY.md)

---

## ⏱️ Timeline and Milestones

### Project Duration
**Total Effort:** 60 hours  
**Timeline:** 6 business days  
**Deadline:** February 2, 2026 (Monday)

### Phase 1 - Foundation (16 hours)
**Days 1-2:**
- Project setup and configuration
- Shared components implementation
- Domain layer for all services
- Database infrastructure (migrations, scripts)

### Phase 2 - Core Services (24 hours)
**Days 3-4:**
- Current Account API (complete)
- Transfer API (complete)
- Fee API (complete)
- Kafka integration

### Phase 3 - Integration and Quality (20 hours)
**Days 5-6:**
- End-to-end integration
- Integration and E2E tests
- Documentation
- Security audit
- Performance testing
- Bug fixes and adjustments

**Detailed planning:** [11-EXECUTION-PLAN.md](11-EXECUTION-PLAN.md)

---

## 📊 Success Metrics

### Technical Metrics
- **Test Coverage:** ≥ 85%
- **API Response Time:** < 200ms (p95)
- **Availability:** ≥ 99.5%
- **Zero Critical Bugs:** At delivery

### Compliance Metrics
- **100% LGPD Compliance:** All requirements implemented
- **100% Audit Coverage:** All write operations audited
- **100% API Documentation:** Complete Swagger/OpenAPI

### Quality Metrics
- **SOLID Principles:** Strictly followed
- **Clean Architecture:** Properly implemented
- **Code Review:** 100% of code reviewed
- **Documentation:** Complete and up-to-date

---

## 🎓 Team Requirements

### Required Skills
- **Backend:** .NET 9, C#, Clean Architecture, DDD, CQRS
- **Database:** EF Core, Dapper, SQL
- **Messaging:** Kafka
- **Caching:** Redis
- **Security:** JWT, OAuth 2.0, encryption
- **Testing:** xUnit, integration testing
- **DevOps:** Docker, Docker Compose

### Team Responsibilities
- **Developers:** Implementation following architecture
- **Architects:** Design and technical decisions
- **Security Team:** Security and compliance review
- **QA:** Testing and quality assurance
- **DevOps:** Infrastructure and deployment

---

## 📚 Next Steps

1. **Read:** [02-ARCHITECTURE.md](02-ARCHITECTURE.md) - System architecture
2. **Review:** [11-EXECUTION-PLAN.md](11-EXECUTION-PLAN.md) - Execution plan
3. **Setup:** Development environment
4. **Start:** Implementation following the sprint plan

---

[← Back to Index](README.md) | [Next: Architecture →](02-ARCHITECTURE.md)
