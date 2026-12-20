# PayFlow

### Smart Payment Tracking & Reconciliation Platform

A full-stack payment tracking and reconciliation platform designed for small businesses.

![PayFlow Dashboard](screenshots/dashboard.png)

PayFlow enables business owners to manage customers and orders, simulate customer payments, track transactions, and reconcile payments against orders. It identifies unmatched transactions, duplicate payments, and amount discrepancies through a rule-based reconciliation engine.

> **Note:** PayFlow is an educational simulation. It does not process real money, connect to banks, or store card details.

---

## Features

| Area | Features |
|---|---|
| Authentication | User registration, login, JWT authentication, PBKDF2 password hashing, protected routes and sign out |
| Dashboard | Revenue overview, transaction statistics, recent transactions, revenue chart and payment status distribution |
| Customers | Create, edit, search, paginate, view customer history and delete eligible customers |
| Orders | Create orders, generate unique order numbers, search, filter by status, pay or cancel orders |
| Payment Simulation | Simulate successful, failed, pending or random payment outcomes with unique transaction references |
| Transactions | Transaction history, search, status and date filters, transaction details and pending payment settlement |
| Reconciliation | Identify matched, unmatched, duplicate and amount-mismatched payments; reconcile eligible transactions and prevent double reconciliation |

---

## Tech Stack

**Frontend**
- Angular 19
- TypeScript
- Chart.js
- HTML and CSS

**Backend**
- C#
- ASP.NET Core Web API
- .NET 10
- Entity Framework Core 10
- LINQ
- JWT Authentication

**Database**
- SQLite (default local development database)
- SQL Server (optional provider)

**Testing and Development**
- xUnit
- Swagger / OpenAPI
- Git and GitHub

---

## Architecture

```text
Angular 19 Frontend
        |
        | HTTP Requests / REST API
        |
ASP.NET Core Web API
        |
        | Controllers
        |
Application Services
        |
        | Entity Framework Core
        |
SQLite / SQL Server
```

The application follows a layered architecture. Controllers handle HTTP requests, services contain business logic, and Entity Framework Core manages database operations.

---

## Application Screenshots

### 1. Dashboard

The dashboard provides an overview of revenue, payment statistics, recent transactions and payment trends.

![PayFlow Dashboard](screenshots/dashboard.png)

### 2. Customer Management

Manage customer records, search customers and view individual customer details and order history.

![Customer Management](screenshots/customers.png)

### 3. Order Management

Create and manage customer orders, monitor payment status and initiate payment simulations.

![Order Management](screenshots/orders.png)

### 4. Transaction History

View transaction records, track payment outcomes and inspect individual transaction details.

![Transaction History](screenshots/transactions.png)

### 5. Payment Reconciliation

Identify matched payments, unmatched transactions, duplicate payments and amount discrepancies.

![Payment Reconciliation](screenshots/reconciliation.png)

---

## Project Structure

```text
PayFlow/
│
├── src/
│   └── PayFlow.Api/
│       ├── Controllers/
│       ├── Services/
│       ├── Entities/
│       ├── DTOs/
│       ├── Data/
│       ├── Enums/
│       ├── Middleware/
│       ├── Security/
│       ├── Migrations/
│       ├── Program.cs
│       └── appsettings.json
│
├── payflow-client/
│   └── src/
│       └── app/
│           ├── core/
│           ├── features/
│           ├── layout/
│           └── shared/
│
├── tests/
│   └── PayFlow.Tests/
│
├── docs/
│   ├── API.md
│   ├── ARCHITECTURE.md
│   └── DATABASE.md
│
├── screenshots/
│   ├── dashboard.png
│   ├── customers.png
│   ├── orders.png
│   ├── transactions.png
│   └── reconciliation.png
│
├── PayFlow.slnx
└── README.md
```

---

## Getting Started

### Prerequisites

- .NET SDK 10
- Node.js and npm
- Visual Studio Code or Visual Studio

### 1. Clone the repository

```bash
git clone https://github.com/yuktidave/PayFlow.git
cd PayFlow
```

### 2. Run the backend

```bash
dotnet restore PayFlow.slnx
dotnet run --project src/PayFlow.Api
```

The API runs at:

`http://localhost:5080`

Swagger documentation:

`http://localhost:5080/swagger`

The application applies database migrations and seeds demo data on startup.

### 3. Run the frontend

Open a second terminal:

```bash
cd payflow-client
npm install
npm start
```

Open the application:

`http://localhost:4200`

### Database Configuration

SQLite is the default database for local development.

The default connection string is:

```text
Data Source=payflow.db
```

The application also supports SQL Server through its database provider configuration. Update the provider and connection string in your local configuration when using SQL Server.

---

## Testing

PayFlow includes automated backend unit tests using xUnit.

Run backend tests:

```bash
dotnet test PayFlow.slnx
```

Build the Angular frontend:

```bash
cd payflow-client
npm run build
```

The backend test suite covers authentication, password hashing, payment outcomes, duplicate payment prevention and reconciliation rules.

**Test status:** 33 backend tests passed during local verification.

---

## Key Engineering Concepts

- RESTful API design
- Layered application architecture
- Dependency injection
- Entity Framework Core and Code First migrations
- LINQ queries and aggregations
- JWT-based authentication
- Password hashing
- Payment state management
- Rule-based transaction reconciliation
- Automated unit testing

---

## Limitations and Future Improvements

- Payments are simulated; no real money is transferred.
- No external payment gateway or banking integration.
- SQLite is used as the default local database.
- Future improvements could include real payment gateway integration, role-based access control, enhanced reporting and deployment to a cloud environment.

---

## Documentation

- [Architecture](docs/ARCHITECTURE.md)
- [Database Schema](docs/DATABASE.md)
- [API Reference](docs/API.md)

---

## Author

**Yukti Dave**

[GitHub Repository](https://github.com/yuktidave/PayFlow)

Built as a full-stack software engineering portfolio project to explore payment processing workflows, transaction management and financial reconciliation systems.