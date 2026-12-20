# API reference

Base URL: `http://localhost:5080/api`. Interactive docs: `/swagger`.
All endpoints except `register` and `login` need `Authorization: Bearer <token>`.
Enums are sent as strings. Errors use RFC 7807 JSON (`title`, `detail`, `status`); validation errors list `errors` by field.

| Status | Meaning |
|---|---|
| 200 / 201 / 204 | Success / created / deleted |
| 400 | Validation failed or business rule violated |
| 401 | Missing, expired or invalid token, or wrong credentials |
| 404 | Resource not found |
| 409 | Conflict (duplicate email, already paid, already reconciled, customer has history) |

## Auth
| Method | Path | Body | Notes |
|---|---|---|---|
| POST | `/auth/register` | `{fullName, email, password}` | 201 with token and user |
| POST | `/auth/login` | `{email, password}` | 200 with token and user |
| GET | `/auth/me` | | Current user |

## Customers
| Method | Path | Notes |
|---|---|---|
| GET | `/customers?search=&page=&pageSize=` | Paged; includes order count and total paid |
| GET | `/customers/lookup` | Id, name, email for dropdowns |
| GET | `/customers/{id}` | |
| POST | `/customers` | `{fullName, email, phone?}`; 409 on duplicate email |
| PUT | `/customers/{id}` | |
| DELETE | `/customers/{id}` | 204; 409 if the customer has orders or transactions |

## Orders
| Method | Path | Notes |
|---|---|---|
| GET | `/orders?search=&status=&customerId=&page=&pageSize=` | |
| GET | `/orders/{id}` | |
| POST | `/orders` | `{customerId, amount, description?}`; number generated |
| POST | `/orders/{id}/cancel` | Only unpaid orders without a pending payment |

## Payments
| Method | Path | Body | Notes |
|---|---|---|---|
| POST | `/payments/simulate` | `{orderId?, customerId?, amount?, paymentMethod, outcome, submittedOrderRef?}` | `outcome`: Successful, Failed, Pending, Random. With `orderId`, amount defaults to the order amount. Without it, `customerId` and `amount` are required. 409 if the order is paid or has a pending payment; 400 if cancelled |
| POST | `/payments/{transactionId}/resolve` | `{outcome: "Successful" \| "Failed"}` | Pending transactions only |

## Transactions
| Method | Path | Notes |
|---|---|---|
| GET | `/transactions?search=&status=&from=&to=&customerId=&page=&pageSize=` | `from`/`to` are dates (inclusive); search matches ID, reference, order number or customer |
| GET | `/transactions/{id}` | |

## Reconciliation
| Method | Path | Body | Notes |
|---|---|---|---|
| GET | `/reconciliation/summary` | | Counts per status plus `awaitingCheck` |
| GET | `/reconciliation?status=&search=&page=&pageSize=` | | |
| POST | `/reconciliation/run` | | Checks all successful transactions without a record |
| POST | `/reconciliation/{transactionId}/reconcile` | `{notes?}` | 400 if Failed or Pending; 409 if already reconciled, Unmatched or Duplicate; note required for AmountMismatch |
| POST | `/reconciliation/{transactionId}/link-order` | `{orderId}` | For Unmatched payments |

## Dashboard
| Method | Path | Notes |
|---|---|---|
| GET | `/dashboard/summary` | Counts, successful total, recent transactions |
| GET | `/dashboard/revenue?days=14` | Daily revenue, zero-filled (max 90 days) |
| GET | `/dashboard/status-distribution` | Count and amount per status |
