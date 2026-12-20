# Database schema

SQL Server, created by EF Core Code First migrations. All money columns are `decimal(18,2)`. All timestamps are `datetime2` (UTC).

```
Customers 1 ──< Orders 1 ──< Transactions 1 ── 0..1 Reconciliations
Customers 1 ──< Transactions
Users     1 ──< Reconciliations (ReconciledByUserId)
```

All foreign keys use `ON DELETE NO ACTION` (Restrict), so financial history cannot be deleted by cascade.

## Users
| Column | Type | Notes |
|---|---|---|
| Id | int | PK, identity |
| FullName | nvarchar(100) | required |
| Email | nvarchar(150) | required, unique |
| PasswordHash | nvarchar(500) | required |
| CreatedAt | datetime2 | required |

## Customers
| Column | Type | Notes |
|---|---|---|
| Id | int | PK |
| FullName | nvarchar(100) | required |
| Email | nvarchar(150) | required, unique |
| Phone | nvarchar(20) | nullable |
| CreatedAt | datetime2 | required |

## Orders
| Column | Type | Notes |
|---|---|---|
| Id | int | PK |
| OrderNumber | nvarchar(30) | required, unique |
| CustomerId | int | FK to Customers, indexed |
| Amount | decimal(18,2) | required |
| Status | int | 0 Unpaid, 1 Paid, 2 Cancelled; indexed |
| Description | nvarchar(250) | nullable |
| CreatedAt | datetime2 | required |

## Transactions
| Column | Type | Notes |
|---|---|---|
| Id | int | PK |
| ReferenceId | nvarchar(40) | required, unique |
| OrderId | int | FK to Orders, **nullable** (payment without order), indexed |
| CustomerId | int | FK to Customers |
| Amount | decimal(18,2) | required |
| Status | int | 0 Pending, 1 Successful, 2 Failed; indexed |
| PaymentMethod | int | 0 Card, 1 BankTransfer, 2 Wallet |
| SubmittedOrderRef | nvarchar(30) | nullable, what the payer typed |
| FailureReason | nvarchar(200) | nullable |
| CreatedAt | datetime2 | required, indexed |
| ProcessedAt | datetime2 | nullable (null while pending) |

## Reconciliations
| Column | Type | Notes |
|---|---|---|
| Id | int | PK |
| TransactionId | int | FK to Transactions, **unique** (one record per transaction) |
| OrderId | int | FK to Orders, nullable |
| ExpectedAmount | decimal(18,2) | nullable (no order) |
| ReceivedAmount | decimal(18,2) | required |
| Status | int | 0 Unmatched, 1 AmountMismatch, 2 Duplicate, 3 Matched, 4 Reconciled; indexed |
| Notes | nvarchar(250) | nullable |
| ReconciledByUserId | int | FK to Users, nullable |
| ReconciledAt | datetime2 | nullable |
| CreatedAt | datetime2 | required |

## Seed data

On first run the API creates a demo user, 12 customers, 36 orders and about 50 transactions covering every case: exact payments, over- and under-payments, a duplicate, failed-then-successful retries, pending and failed payments, cancelled orders, and four payments with missing or wrong order references. Reconciliation is then run and about two thirds of the clean matches are signed off.
