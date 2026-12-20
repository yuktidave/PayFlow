# PayFlow

**Smart payment tracking and reconciliation for small businesses.**

PayFlow lets a business owner manage customers and orders, simulate customer payments, track every transaction, and reconcile payments against orders to spot unmatched, duplicate and mismatched amounts.

> PayFlow is an educational simulation. It does not process real money, connect to banks or store card details.

## Features

| Area | What it does |
|---|---|
| Authentication | Registration, login, PBKDF2 password hashing, JWT, protected routes, sign out |
| Dashboard | Totals by status, successful revenue, recent transactions, revenue chart, status distribution. All values come from SQL Server through the API |
| Customers | Create, edit, search, paginate, view history, delete only when the customer has no orders or transactions |
| Orders | Generated order numbers (`ORD-yyyyMMdd-0001`), search and status filter, pay or cancel |
| Payment simulation | Pay an order or record an incoming payment with no order; choose success, failed, pending or random; unique `TXN-` reference; blocks paying a paid, cancelled or pending order |
| Transactions | Search by ID, reference, order or customer; filter by status and date; detail page; settle pending payments |
| Reconciliation | Classifies every successful payment as Matched, Amount mismatch, Unmatched or Duplicate; sign-off to Reconciled; failed and pending payments are rejected; double reconciliation is blocked |

## Tech stack

Angular 19 (standalone components, TypeScript, Chart.js) , ASP.NET Core Web API (C#, .NET 10), Entity Framework Core 10 (Code First migrations, LINQ), SQL Server, JWT, Swagger, xUnit.

## Prerequisites

- .NET SDK 10 (see "Other .NET versions" below)
- Node.js 20 or newer and npm
- SQL Server: LocalDB (Windows, installed with Visual Studio), SQL Server Express/Developer, or Docker (`docker compose up -d`)

## Quick start

```powershell
# 1. One-time setup: installs dotnet-ef, builds, creates the migration, runs tests, installs npm packages
./scripts/setup.ps1          # macOS/Linux: ./scripts/setup.sh

# 2. Run the API (creates the database, applies migrations, seeds demo data)
dotnet run --project src/PayFlow.Api
#    Swagger UI: http://localhost:5080/swagger

# 3. Run the frontend in a second terminal
cd payflow-client
npm start
#    App: http://localhost:4200
```

**Demo login:** `demo@payflow.test` / `Demo@1234`

### Manual setup (what the script does)

```bash
dotnet tool install --global dotnet-ef
dotnet new sln -n PayFlow
dotnet sln add src/PayFlow.Api tests/PayFlow.Tests
dotnet ef migrations add InitialCreate --project src/PayFlow.Api
dotnet test
cd payflow-client && npm install
```

The API applies migrations and seeds demo data on startup, so there is no separate `database update` step.

### Database connection

`src/PayFlow.Api/appsettings.json` defaults to LocalDB:

```
Server=(localdb)\MSSQLLocalDB;Database=PayFlowDb;Trusted_Connection=True;TrustServerCertificate=True
```

For Docker or another server, override it without editing the file:

```bash
dotnet user-secrets init --project src/PayFlow.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost,1433;Database=PayFlowDb;User Id=sa;Password=PayFlow_Dev#2026;TrustServerCertificate=True" --project src/PayFlow.Api
```

### Other .NET versions

The projects target `net10.0`. For .NET 8 or 9, change `TargetFramework` in both `.csproj` files and set the `Microsoft.EntityFrameworkCore.*` and `JwtBearer` package versions to the matching `8.0.x` or `9.0.x`.

## Project structure

```
PayFlow/
├── src/PayFlow.Api/            ASP.NET Core Web API
│   ├── Controllers/            HTTP endpoints (thin)
│   ├── Services/               Business rules
│   ├── Entities/               Database tables as C# classes
│   ├── DTOs/                   Request and response shapes
│   ├── Data/                   DbContext, seeder, migrations
│   ├── Middleware/             Global exception handling
│   ├── Security/               Password hashing
│   └── Program.cs              Wiring: DI, JWT, CORS, Swagger
├── tests/PayFlow.Tests/        xUnit tests for payments, reconciliation, auth
├── payflow-client/             Angular application
│   └── src/app/
│       ├── core/               Models, API services, auth, interceptor, guards
│       ├── shared/             Badge, modal, pagination, transaction table
│       ├── layout/             Sidebar shell
│       └── features/           One folder per page group
└── docs/                       Architecture, database and API documentation
```

## Documentation

- [Architecture](docs/ARCHITECTURE.md)
- [Database schema](docs/DATABASE.md)
- [API reference](docs/API.md)

## Testing

```bash
dotnet test                         # backend unit tests
cd payflow-client && npm run build  # frontend type-check and production build
```

Backend tests use the EF Core in-memory provider and cover payment outcomes, duplicate payment prevention, every reconciliation status, the rule that failed and pending payments cannot be reconciled, double reconciliation, password hashing and authentication.

## Resume description

**PayFlow, Payment Tracking and Reconciliation Platform** (C#, ASP.NET Core, EF Core, SQL Server, Angular, TypeScript)
Built a full-stack payment simulation platform with JWT authentication, a layered REST API and a rule-based reconciliation engine that matches payments to orders and flags unmatched, duplicate and mismatched transactions. Designed a relational SQL Server schema with Code First migrations, wrote LINQ aggregations for a revenue dashboard, and covered the payment and reconciliation logic with xUnit tests.

## Screenshots

Add screenshots of the dashboard, payment simulation and reconciliation pages to `docs/screenshots/` and link them here after running the app.
