# 📚 Library Management System — Backend API

An enterprise-grade Library Management API built with **ASP.NET Core 9**, featuring JWT authentication, role-based authorization, and comprehensive library management capabilities.

> 🔗 **Frontend repo:** [library-management-frontend](https://github.com/fuadhasan01/LibraryManagementSystemFrontend) — the Angular 14 client for this API.

---

## 🎯 Overview

This solution demonstrates a full-stack implementation following **Clean/Onion Architecture** with **Domain-Driven Design** principles. The API provides a complete library management backend including book management, member management, branch management, borrow/return operations, a reservation queue, and detailed reporting.

### Key Features

- ✅ **Authentication & Authorization** — JWT-based authentication with role-based access control (Admin, Librarian, Member)
- ✅ **Book Management** — Full CRUD with inventory tracking, search, and filtering
- ✅ **Member Management** — Complete member lifecycle with borrowing limits and fine tracking
- ✅ **Branch Management** — Multi-branch support with inventory distribution
- ✅ **Borrow & Return** — Complete borrowing workflow with automatic fine calculation
- ✅ **Reservation Queue** — Book reservation system with queue positioning and auto-expiry
- ✅ **Reports** — Comprehensive analytics with 4+ report types
- ✅ **Swagger/OpenAPI** — Full interactive API documentation

---

## 🏗️ Architecture (Clean/Onion)

```
LibraryManagementSystem/
├── src/
│   ├── Library.Domain/          # Entities, Enums, Business Rules
│   ├── Library.Application/     # DTOs, Interfaces, Validators
│   ├── Library.Infrastructure/  # EF Core, Repositories, JWT
│   └── Library.API/             # Controllers, Middleware
├── tests/
│   └── Library.Tests/           # Unit & Integration Tests
├── docker-compose.yml
├── README.md
├── .gitignore
└── LibraryManagementSystem.sln
```

Dependencies point inward: `Library.Domain` sits at the core with no external dependencies, and outer layers (`Infrastructure`, `API`) depend on inner layers through interfaces, not the other way around.

### Technology Stack

| Layer | Technology |
|---|---|
| **Framework** | ASP.NET Core 9 |
| **Database** | PostgreSQL 15 with Entity Framework Core |
| **Authentication** | JWT Bearer Tokens |
| **Validation** | FluentValidation |
| **Logging** | Serilog |
| **API Documentation** | Swagger / OpenAPI |
| **Testing** | xUnit, Moq, FluentAssertions |

---

## 🚀 Getting Started

### Prerequisites

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (for PostgreSQL)
- [PostgreSQL 15](https://www.postgresql.org/) (optional, Docker recommended)

### Quick Start

```bash
# 1. Clone the repository
git clone https://github.com/fuadhasan01/LibraryManagementSystemAPI.git
cd library-management-system

# 2. Start PostgreSQL with Docker
docker-compose up -d

# 3. Restore dependencies
dotnet restore

# 4. Apply database migrations
cd src/Library.API
dotnet ef database update

# 5. Run the API
dotnet run
```

The frontend runs separately — see the [frontend repo](https://github.com/fuadhasan01/LibraryManagementSystemFrontend) for setup instructions.

### Default Test Credentials

| Role | Email | Password |
|---|---|---|
| Admin | `admin@library.com` | `Admin@123` |
| Librarian | `librarian@library.com` | `Librarian@123` |
| Member | `member@library.com` | `Member@123` |

---

## 📋 API Endpoints

### Authentication

| Method | Endpoint | Description |
|---|---|---|
| POST | `/api/auth/login` | User login |

### Book Management

| Method | Endpoint | Description | Access |
|---|---|---|---|
| GET | `/api/books` | Get all books | Authenticated |
| GET | `/api/books/{id}` | Get book by ID | Authenticated |
| POST | `/api/books` | Create book | Admin/Librarian |
| PUT | `/api/books/{id}` | Update book | Admin/Librarian |
| DELETE | `/api/books/{id}` | Delete book | Admin |

### Member Management

| Method | Endpoint | Description | Access |
|---|---|---|---|
| GET | `/api/members` | Get all members | Admin/Librarian |
| POST | `/api/members` | Create member | Admin |
| PUT | `/api/members/{id}` | Update member | Admin |
| DELETE | `/api/members/{id}` | Delete member | Admin |

### Branch Management

| Method | Endpoint | Description | Access |
|---|---|---|---|
| GET | `/api/branches` | Get all branches | Admin/Librarian |
| POST | `/api/branches` | Create branch | Admin |
| PUT | `/api/branches/{id}` | Update branch | Admin |
| DELETE | `/api/branches/{id}` | Delete branch | Admin |
| GET | `/api/branches/{id}/inventory` | Get branch inventory | Admin/Librarian |

### Borrow & Return

| Method | Endpoint | Description | Access |
|---|---|---|---|
| POST | `/api/borrow/borrow` | Borrow a book | Admin/Librarian |
| POST | `/api/borrow/return` | Return a book | Admin/Librarian |
| GET | `/api/borrow/transactions` | Get borrow history | Admin/Librarian |
| GET | `/api/borrow/member/{memberId}` | Get member's history | Authenticated |
| GET | `/api/borrow/current/{memberId}` | Get current borrows | Authenticated |

### Reservations

| Method | Endpoint | Description | Access |
|---|---|---|---|
| GET | `/api/reservations` | Get all reservations | Admin/Librarian |
| POST | `/api/reservations` | Create reservation | Admin/Librarian |
| PUT | `/api/reservations/{id}/status` | Update status | Admin/Librarian |
| DELETE | `/api/reservations/{id}` | Cancel reservation | Admin |
| POST | `/api/reservations/process-expired` | Process expired reservations | Admin |

### Reports

| Method | Endpoint | Description | Access |
|---|---|---|---|
| GET | `/api/reports/dashboard` | Dashboard statistics | Admin/Librarian |
| GET | `/api/reports/books/popular` | Popular books | Admin/Librarian |
| GET | `/api/reports/members/active` | Active members | Admin/Librarian |
| GET | `/api/reports/borrows/trends` | Borrow trends | Admin/Librarian |
| GET | `/api/reports/overdue` | Overdue books | Admin/Librarian |
| GET | `/api/reports/inventory` | Inventory report | Admin/Librarian |
| GET | `/api/reports/fines` | Fines report | Admin/Librarian |

---

## 🧪 Running Tests

```bash
cd tests/Library.Tests

# Run all tests
dotnet test

# Run a specific test class
dotnet test --filter "BookValidatorTests"
```

### Test Coverage Summary

| Test Category | Tests | Status |
|---|---|---|
| Validators | 6 | ✅ All Passing |
| Services | 8 | ✅ All Passing |
| Integration | 2 | ✅ All Passing |
| **Total** | **16** | ✅ **All Passing** |

---

## 🐳 Docker Support

```bash
# Start PostgreSQL and pgAdmin
docker-compose up -d

# Stop containers
docker-compose down

# View logs
docker-compose logs -f
```

---

## 📁 Database Migrations

```bash
dotnet ef migrations add MigrationName
dotnet ef database update
dotnet ef migrations remove
```

## 🏆 Design Patterns & Best Practices

| Pattern | Implementation |
|---|---|
| Repository Pattern | Generic `Repository<T>` with `IRepository<T>` |
| Unit of Work | `IUnitOfWork` for transaction management |
| Dependency Injection | Used throughout all layers |
| DTO Pattern | Clean separation of domain and presentation models |
| Strategy Pattern | Fine calculation and validation logic |
| Middleware Pattern | Global exception handling |
| Factory Pattern | Repository and service creation |
| SOLID Principles | Applied consistently across all layers |

---

## 🔒 Security Features

- ✅ JWT token-based authentication
- ✅ Role-based authorization (Admin, Librarian, Member)
- ✅ Password hashing
- ✅ Input validation with FluentValidation
- ✅ SQL injection prevention via EF Core
- ✅ HTTPS enforcement
- ✅ CORS configuration
- ✅ Secure configuration management

---

## 🧪 Testing Approach

**Unit Tests** — validators, service logic with mocked dependencies, async/await correctness, edge cases and boundary conditions.

**Integration Tests** — CRUD operations against an in-memory database, end-to-end business workflows, transaction commit/rollback scenarios.

---

## 📊 Performance Optimizations

- ✅ Async/await throughout the application
- ✅ Pagination on all list endpoints
- ✅ Efficient database access with EF Core
- ✅ Indexing on frequently queried fields
- ✅ Repository pattern for data abstraction
- ✅ Lazy-loading prevention

---

## 💡 What I Would Add Given More Time

- CI/CD pipeline with GitHub Actions
- Redis caching for performance
- Background jobs with Hangfire
- Excel/PDF export for reports
- Email notifications for due dates and reservations

---

## ✅ Requirements Checklist

| Requirement | Status |
|---|---|
| RESTful Backend API | ✅ Complete |
| JWT Authentication | ✅ Complete |
| Role-based Authorization | ✅ Complete |
| Branch Management | ✅ Complete |
| Book Management | ✅ Complete |
| Member Management | ✅ Complete |
| Borrow & Return Management | ✅ Complete |
| Reservation Queue | ✅ Complete |
| Reports | ✅ Complete |
| Clean/Onion Architecture | ✅ Complete |
| Dependency Injection | ✅ Complete |
| SOLID Principles | ✅ Complete |
| Design Patterns | ✅ Complete |
| FluentValidation | ✅ Complete |
| Centralized Exception Handling | ✅ Complete |
| Logging (Serilog) | ✅ Complete |
| Secure Coding Practices | ✅ Complete |
| Asynchronous Programming | ✅ Complete |
| Efficient Database Access | ✅ Complete |
| Unit Testing | ✅ Complete |
| Swagger/OpenAPI | ✅ Complete |
| Docker Support | ✅ Complete |

---

## 👤 Author

**Fuad Hasan**
Software Engineer

- Email: `<labib.knc@gmail.com>`
- GitHub: `@<https://github.com/fuadhasan01>`
- LinkedIn: `<https://www.linkedin.com/in/fuadhasan01/>`

---
