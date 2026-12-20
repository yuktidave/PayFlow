export type TransactionStatus = 'Pending' | 'Successful' | 'Failed';
export type OrderStatus = 'Unpaid' | 'Paid' | 'Cancelled';
export type PaymentMethod = 'Card' | 'BankTransfer' | 'Wallet';
export type SimulatedOutcome = 'Successful' | 'Failed' | 'Pending' | 'Random';
export type ReconciliationStatus = 'Unmatched' | 'AmountMismatch' | 'Duplicate' | 'Matched' | 'Reconciled';

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface AuthUser { id: number; fullName: string; email: string; }
export interface AuthResponse { token: string; expiresAt: string; user: AuthUser; }
export interface LoginRequest { email: string; password: string; }
export interface RegisterRequest { fullName: string; email: string; password: string; }

export interface Customer {
  id: number;
  fullName: string;
  email: string;
  phone: string | null;
  createdAt: string;
  orderCount: number;
  totalPaid: number;
}
export interface CustomerRequest { fullName: string; email: string; phone: string | null; }
export interface CustomerLookup { id: number; fullName: string; email: string; }

export interface Order {
  id: number;
  orderNumber: string;
  customerId: number;
  customerName: string;
  amount: number;
  status: OrderStatus;
  description: string | null;
  createdAt: string;
}
export interface CreateOrderRequest { customerId: number; amount: number; description: string | null; }

export interface Transaction {
  id: number;
  referenceId: string;
  orderId: number | null;
  orderNumber: string | null;
  orderAmount: number | null;
  customerId: number;
  customerName: string;
  amount: number;
  status: TransactionStatus;
  paymentMethod: PaymentMethod;
  submittedOrderRef: string | null;
  failureReason: string | null;
  createdAt: string;
  processedAt: string | null;
  reconciliationStatus: ReconciliationStatus | null;
}

export interface SimulatePaymentRequest {
  orderId: number | null;
  customerId: number | null;
  amount: number | null;
  paymentMethod: PaymentMethod;
  outcome: SimulatedOutcome;
  submittedOrderRef: string | null;
}

export interface Reconciliation {
  id: number;
  transactionId: number;
  referenceId: string;
  transactionDate: string;
  orderId: number | null;
  orderNumber: string | null;
  customerName: string;
  submittedOrderRef: string | null;
  expectedAmount: number | null;
  receivedAmount: number;
  difference: number | null;
  status: ReconciliationStatus;
  notes: string | null;
  reconciledBy: string | null;
  reconciledAt: string | null;
}

export interface ReconciliationSummary {
  matched: number;
  amountMismatch: number;
  unmatched: number;
  duplicate: number;
  reconciled: number;
  awaitingCheck: number;
}

export interface ReconciliationRunResult {
  processed: number;
  matched: number;
  amountMismatch: number;
  unmatched: number;
  duplicate: number;
}

export interface DashboardSummary {
  totalTransactions: number;
  successfulTransactions: number;
  failedTransactions: number;
  pendingTransactions: number;
  totalSuccessfulAmount: number;
  totalCustomers: number;
  unpaidOrders: number;
  needsReconciliation: number;
  recentTransactions: Transaction[];
}
export interface RevenuePoint { date: string; revenue: number; count: number; }
export interface StatusCount { status: TransactionStatus; count: number; amount: number; }
