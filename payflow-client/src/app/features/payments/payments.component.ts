import { Component, OnInit, inject } from '@angular/core';
import { CurrencyPipe } from '@angular/common';
import { FormsModule, NgForm } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { CustomerService, OrderService, PaymentService } from '../../core/api.services';
import { CustomerLookup, Order, PaymentMethod, SimulatedOutcome, Transaction } from '../../core/models';
import { errorMessage } from '../../core/http-utils';
import { ToastService } from '../../core/toast.service';
import { environment } from '../../../environments/environment';
import { StatusBadgeComponent } from '../../shared/status-badge.component';

@Component({
  selector: 'app-payments',
  standalone: true,
  imports: [FormsModule, RouterLink, CurrencyPipe, StatusBadgeComponent],
  template: `
    <div class="page">
      <div class="page-header">
        <div>
          <h1>Payment simulation</h1>
          <p>Practice payments without moving real money. Choose how the "bank" should respond.</p>
        </div>
      </div>

      <div class="grid-2" style="align-items: start">
        <form class="card" #f="ngForm" (ngSubmit)="submit(f)" novalidate>
          <div class="card-body">
            @if (error) { <div class="alert alert-error" role="alert">{{ error }}</div> }

            <div class="field">
              <span class="label-text">Payment type</span>
              <div class="seg cols-2" role="group" aria-label="Payment type">
                <button type="button" [class.on]="mode === 'order'" (click)="mode = 'order'"><strong>Pay an order</strong><span>Customer pays an existing order</span></button>
                <button type="button" [class.on]="mode === 'incoming'" (click)="mode = 'incoming'"><strong>Incoming payment</strong><span>Money arrives with no order reference</span></button>
              </div>
            </div>

            @if (mode === 'order') {
              <div class="field">
                <label for="order">Unpaid order</label>
                <select id="order" name="order" [(ngModel)]="orderId" (ngModelChange)="onOrderChange()">
                  <option [ngValue]="null" disabled>Select an order</option>
                  @for (o of orders; track o.id) {
                    <option [ngValue]="o.id">{{ o.orderNumber }} - {{ o.customerName }} - {{ o.amount | currency: currency }}</option>
                  }
                </select>
                @if (ordersLoaded && orders.length === 0) { <span class="hint">All orders are paid. <a routerLink="/orders/new">Create a new order.</a></span> }
              </div>
            } @else {
              <div class="field">
                <label for="customer">Customer</label>
                <select id="customer" name="customer" [(ngModel)]="customerId">
                  <option [ngValue]="null" disabled>Select a customer</option>
                  @for (c of customers; track c.id) { <option [ngValue]="c.id">{{ c.fullName }}</option> }
                </select>
              </div>
              <div class="field">
                <label for="ref">Order reference the payer entered (optional)</label>
                <input id="ref" name="ref" [(ngModel)]="submittedRef" maxlength="30" placeholder="Leave empty for a missing reference">
              </div>
            }

            <div class="form-row">
              <div class="field">
                <label for="amount">Amount</label>
                <input id="amount" name="amount" type="number" step="0.01" min="0.01" [(ngModel)]="amount" required>
                @if (mode === 'order' && selectedOrder && amount !== selectedOrder.amount) {
                  <span class="hint">Differs from the order amount, so reconciliation will flag it.</span>
                }
              </div>
              <div class="field">
                <label for="method">Method</label>
                <select id="method" name="method" [(ngModel)]="method">
                  <option value="Card">Card</option>
                  <option value="BankTransfer">Bank transfer</option>
                  <option value="Wallet">Wallet</option>
                </select>
              </div>
            </div>

            <div class="field" style="margin-bottom: 0">
              <span class="label-text">Simulated outcome</span>
              <div class="seg cols-4" role="group" aria-label="Simulated outcome">
                @for (o of outcomes; track o.value) {
                  <button type="button" [class.on]="outcome === o.value" (click)="outcome = o.value"><strong>{{ o.label }}</strong><span>{{ o.hint }}</span></button>
                }
              </div>
            </div>
          </div>
          <div class="modal-foot">
            <button class="btn btn-primary" type="submit" [disabled]="submitting">{{ submitting ? 'Processing...' : 'Run simulated payment' }}</button>
          </div>
        </form>

        <div class="card">
          <div class="card-head"><h2>Result</h2></div>
          <div class="card-body">
            @if (result) {
              <div class="alert" [class.alert-ok]="result.status === 'Successful'" [class.alert-error]="result.status === 'Failed'" [class.alert-info]="result.status === 'Pending'">
                @switch (result.status) {
                  @case ('Successful') { Payment succeeded. }
                  @case ('Failed') { Payment failed: {{ result.failureReason }}. }
                  @default { Payment is pending. Settle it from the transaction page. }
                }
              </div>
              <dl class="kv">
                <dt>Reference</dt><dd class="ref">{{ result.referenceId }}</dd>
                <dt>Status</dt><dd><app-status-badge [status]="result.status" /></dd>
                <dt>Amount</dt><dd>{{ result.amount | currency: currency }}</dd>
                <dt>Customer</dt><dd>{{ result.customerName }}</dd>
                <dt>Order</dt><dd>{{ result.orderNumber || 'No order' }}</dd>
              </dl>
              <div style="margin-top: 18px; display: flex; gap: 10px">
                <a class="btn btn-secondary btn-sm" [routerLink]="['/transactions', result.id]">View details</a>
                <a class="btn btn-secondary btn-sm" routerLink="/reconciliation">Go to reconciliation</a>
              </div>
            } @else {
              <div class="empty"><strong>No payment yet</strong>Run a simulation and the transaction appears here.</div>
            }
          </div>
        </div>
      </div>
    </div>
  `
})
export class PaymentsComponent implements OnInit {
  private route = inject(ActivatedRoute);
  private ordersApi = inject(OrderService);
  private customersApi = inject(CustomerService);
  private paymentsApi = inject(PaymentService);
  private toast = inject(ToastService);

  currency = environment.currency;
  outcomes: { value: SimulatedOutcome; label: string; hint: string }[] = [
    { value: 'Successful', label: 'Success', hint: 'Money received' },
    { value: 'Failed', label: 'Failed', hint: 'Declined' },
    { value: 'Pending', label: 'Pending', hint: 'Not settled yet' },
    { value: 'Random', label: 'Random', hint: '70 / 15 / 15' }
  ];

  mode: 'order' | 'incoming' = 'order';
  orders: Order[] = [];
  ordersLoaded = false;
  customers: CustomerLookup[] = [];

  orderId: number | null = null;
  customerId: number | null = null;
  amount: number | null = null;
  method: PaymentMethod = 'Card';
  outcome: SimulatedOutcome = 'Successful';
  submittedRef = '';

  result?: Transaction;
  error = '';
  submitting = false;

  get selectedOrder(): Order | undefined {
    return this.orders.find(o => o.id === this.orderId);
  }

  ngOnInit(): void {
    forkJoin({
      orders: this.ordersApi.list({ status: 'Unpaid', page: 1, pageSize: 100 }),
      customers: this.customersApi.lookup()
    }).subscribe({
      next: r => {
        this.orders = r.orders.items;
        this.customers = r.customers;
        this.ordersLoaded = true;

        const preset = Number(this.route.snapshot.queryParamMap.get('orderId'));
        if (preset && this.orders.some(o => o.id === preset)) {
          this.orderId = preset;
          this.onOrderChange();
        }
      },
      error: err => (this.error = errorMessage(err))
    });
  }

  onOrderChange(): void {
    this.amount = this.selectedOrder?.amount ?? null;
  }

  submit(form: NgForm): void {
    this.error = '';
    if (this.mode === 'order' && !this.orderId) { this.error = 'Select an order to pay.'; return; }
    if (this.mode === 'incoming' && !this.customerId) { this.error = 'Select the customer who sent the payment.'; return; }
    if (!this.amount || this.amount <= 0) { this.error = 'Enter an amount greater than zero.'; return; }

    this.submitting = true;
    this.paymentsApi.simulate({
      orderId: this.mode === 'order' ? this.orderId : null,
      customerId: this.mode === 'incoming' ? this.customerId : null,
      amount: this.amount,
      paymentMethod: this.method,
      outcome: this.outcome,
      submittedOrderRef: this.mode === 'incoming' ? this.submittedRef.trim() || null : null
    }).subscribe({
      next: t => {
        this.result = t;
        this.submitting = false;
        this.toast.success(`Transaction ${t.referenceId} recorded.`);
        this.orderId = null;
        this.amount = null;
        this.refreshOrders();
      },
      error: err => {
        this.error = errorMessage(err);
        this.submitting = false;
      }
    });
  }

  private refreshOrders(): void {
    this.ordersApi.list({ status: 'Unpaid', page: 1, pageSize: 100 }).subscribe(r => (this.orders = r.items));
  }
}
