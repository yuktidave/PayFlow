# Architecture

```
Angular (browser)  --HTTP/JSON-->  ASP.NET Core Web API  --EF Core-->  SQL Server
   :4200                              :5080
```

## Backend layers

| Layer | Responsibility | Example |
|---|---|---|
| Controllers | Receive the HTTP request, call a service, return a status code. No business rules | `PaymentsController.Simulate` |
| Services | All business rules and LINQ queries | `PaymentService`, `ReconciliationService` |
| Data (`PayFlowDbContext`) | Maps entities to tables, relationships, indexes, decimal precision | `Data/PayFlowDbContext.cs` |
| Entities | Plain C# classes that become tables | `Order`, `Transaction` |
| DTOs | Shapes of data crossing the API boundary; carry validation attributes | `SimulatePaymentRequest` |
| Middleware | Converts exceptions into HTTP errors | `ExceptionHandlingMiddleware` |

Design decisions:

- **No repository layer.** `DbContext` already acts as a unit of work and repository; wrapping it adds code without adding value at this size.
- **DTOs everywhere.** Entities never leave the service layer, so the password hash cannot leak and the API contract stays stable.
- **Business exceptions.** Services throw `NotFoundException` (404), `ConflictException` (409), `BusinessRuleException` (400) or `AuthenticationFailedException` (401). One middleware maps them to RFC 7807 problem responses.
- **Pure rule function.** `ReconciliationRules.Classify` has no database access, so the core decision is trivial to unit test.
- **Money is `decimal(18,2)`**, never floating point.
- **Dates are stored and sent as UTC** (a value converter marks them UTC so JSON ends in `Z`).

## Payment flow

1. The client posts to `/api/payments/simulate`.
2. `PaymentService` validates the order (not paid, not cancelled, no pending payment) and picks the outcome.
3. A `Transaction` with a unique `TXN-` reference is created. If the outcome is Successful and an order is linked, the order becomes Paid. This happens in a single `SaveChanges`, so both changes commit together.
4. Pending payments can later be resolved to Successful or Failed.

## Reconciliation rules

Only **Successful** transactions are reconciled. For each one:

| Condition | Status |
|---|---|
| No order linked | Unmatched |
| An earlier successful payment exists for the same order | Duplicate |
| Order amount equals payment amount | Matched |
| Order amount differs | AmountMismatch |

Actions:

- **Reconcile** a Matched payment: becomes Reconciled, records who and when.
- **Accept with note** an AmountMismatch: requires a note.
- **Link to order** an Unmatched payment: re-evaluates the status against the chosen order.
- Duplicate and Unmatched payments cannot be reconciled directly; Reconciled ones cannot be reconciled again; Failed and Pending transactions are rejected with HTTP 400.

Note: a short or excess payment still marks the order Paid at payment time (the simulated gateway accepted the money). Reconciliation exists to catch exactly that discrepancy.

## Frontend

Standalone Angular components with lazy-loaded routes. `AuthService` stores the JWT; `authInterceptor` attaches it and signs the user out on 401; `authGuard` protects routes. One API service per backend area lives in `core/api.services.ts`. Pages use template-driven forms and plain component state; the dashboard draws charts with Chart.js.

## Security notes

- Passwords: PBKDF2-SHA256, 210,000 iterations, random 16-byte salt.
- JWT signed with HMAC-SHA256. **Replace `Jwt:Key` before any real deployment** (use user secrets or environment variables).
- CORS is limited to the origins in `Cors:AllowedOrigins`.
