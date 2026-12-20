import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { toParams } from './http-utils';
import {
  Customer, CustomerLookup, CustomerRequest, CreateOrderRequest, DashboardSummary, Order, OrderStatus,
  PagedResult, Reconciliation, ReconciliationRunResult, ReconciliationStatus, ReconciliationSummary,
  RevenuePoint, SimulatePaymentRequest, StatusCount, Transaction, TransactionStatus
} from './models';

const api = environment.apiUrl;

@Injectable({ providedIn: 'root' })
export class CustomerService {
  private http = inject(HttpClient);

  list(search: string, page: number, pageSize = 10): Observable<PagedResult<Customer>> {
    return this.http.get<PagedResult<Customer>>(`${api}/customers`, { params: toParams({ search, page, pageSize }) });
  }
  lookup(): Observable<CustomerLookup[]> { return this.http.get<CustomerLookup[]>(`${api}/customers/lookup`); }
  get(id: number): Observable<Customer> { return this.http.get<Customer>(`${api}/customers/${id}`); }
  create(body: CustomerRequest): Observable<Customer> { return this.http.post<Customer>(`${api}/customers`, body); }
  update(id: number, body: CustomerRequest): Observable<Customer> { return this.http.put<Customer>(`${api}/customers/${id}`, body); }
  delete(id: number): Observable<void> { return this.http.delete<void>(`${api}/customers/${id}`); }
}

@Injectable({ providedIn: 'root' })
export class OrderService {
  private http = inject(HttpClient);

  list(filters: { search?: string; status?: OrderStatus | ''; customerId?: number | null; page: number; pageSize?: number }): Observable<PagedResult<Order>> {
    return this.http.get<PagedResult<Order>>(`${api}/orders`, {
      params: toParams({ search: filters.search, status: filters.status, customerId: filters.customerId, page: filters.page, pageSize: filters.pageSize ?? 10 })
    });
  }
  create(body: CreateOrderRequest): Observable<Order> { return this.http.post<Order>(`${api}/orders`, body); }
  cancel(id: number): Observable<Order> { return this.http.post<Order>(`${api}/orders/${id}/cancel`, {}); }
}

@Injectable({ providedIn: 'root' })
export class PaymentService {
  private http = inject(HttpClient);

  simulate(body: SimulatePaymentRequest): Observable<Transaction> {
    return this.http.post<Transaction>(`${api}/payments/simulate`, body);
  }
  resolve(transactionId: number, outcome: Exclude<TransactionStatus, 'Pending'>): Observable<Transaction> {
    return this.http.post<Transaction>(`${api}/payments/${transactionId}/resolve`, { outcome });
  }
}

@Injectable({ providedIn: 'root' })
export class TransactionService {
  private http = inject(HttpClient);

  list(filters: { search?: string; status?: TransactionStatus | ''; from?: string; to?: string; customerId?: number | null; page: number; pageSize?: number }): Observable<PagedResult<Transaction>> {
    return this.http.get<PagedResult<Transaction>>(`${api}/transactions`, {
      params: toParams({ search: filters.search, status: filters.status, from: filters.from, to: filters.to, customerId: filters.customerId, page: filters.page, pageSize: filters.pageSize ?? 10 })
    });
  }
  get(id: number): Observable<Transaction> { return this.http.get<Transaction>(`${api}/transactions/${id}`); }
}

@Injectable({ providedIn: 'root' })
export class ReconciliationService {
  private http = inject(HttpClient);

  summary(): Observable<ReconciliationSummary> { return this.http.get<ReconciliationSummary>(`${api}/reconciliation/summary`); }
  list(status: ReconciliationStatus | '', search: string, page: number, pageSize = 10): Observable<PagedResult<Reconciliation>> {
    return this.http.get<PagedResult<Reconciliation>>(`${api}/reconciliation`, { params: toParams({ status, search, page, pageSize }) });
  }
  run(): Observable<ReconciliationRunResult> { return this.http.post<ReconciliationRunResult>(`${api}/reconciliation/run`, {}); }
  reconcile(transactionId: number, notes: string | null): Observable<Reconciliation> {
    return this.http.post<Reconciliation>(`${api}/reconciliation/${transactionId}/reconcile`, { notes });
  }
  linkOrder(transactionId: number, orderId: number): Observable<Reconciliation> {
    return this.http.post<Reconciliation>(`${api}/reconciliation/${transactionId}/link-order`, { orderId });
  }
}

@Injectable({ providedIn: 'root' })
export class DashboardService {
  private http = inject(HttpClient);

  summary(): Observable<DashboardSummary> { return this.http.get<DashboardSummary>(`${api}/dashboard/summary`); }
  revenue(days: number): Observable<RevenuePoint[]> { return this.http.get<RevenuePoint[]>(`${api}/dashboard/revenue`, { params: toParams({ days }) }); }
  statusDistribution(): Observable<StatusCount[]> { return this.http.get<StatusCount[]>(`${api}/dashboard/status-distribution`); }
}
