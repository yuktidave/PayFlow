import { Component, OnInit, inject } from '@angular/core';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { PaymentService, TransactionService } from '../../core/api.services';
import { Transaction } from '../../core/models';
import { errorMessage } from '../../core/http-utils';
import { ToastService } from '../../core/toast.service';
import { environment } from '../../../environments/environment';
import { StatusBadgeComponent } from '../../shared/status-badge.component';

@Component({
  selector: 'app-transaction-details',
  standalone: true,
  imports: [CurrencyPipe, DatePipe, RouterLink, StatusBadgeComponent],
  template: `
    <div class="page">
      <a class="back" routerLink="/transactions">Back to transactions</a>
      @if (error) { <div class="alert alert-error">{{ error }}</div> }

      @if (t) {
        <div class="page-header">
          <div>
            <h1 class="ref">{{ t.referenceId }}</h1>
            <p>Transaction {{ t.id }} for {{ t.customerName }}</p>
          </div>
          <app-status-badge [status]="t.status" />
        </div>

        @if (t.status === 'Pending') {
          <div class="alert alert-info" style="display: flex; justify-content: space-between; align-items: center; gap: 12px; flex-wrap: wrap">
            <span>This payment is waiting to be settled.</span>
            <span style="display: flex; gap: 8px">
              <button class="btn btn-primary btn-sm" type="button" [disabled]="busy" (click)="resolve('Successful')">Mark successful</button>
              <button class="btn btn-danger btn-sm" type="button" [disabled]="busy" (click)="resolve('Failed')">Mark failed</button>
            </span>
          </div>
        }

        <div class="grid-2" style="align-items: start">
          <div class="card">
            <div class="card-head"><h2>Payment</h2></div>
            <div class="card-body">
              <dl class="kv">
                <dt>Amount</dt><dd class="amount">{{ t.amount | currency: currency }}</dd>
                <dt>Method</dt><dd>{{ label(t.paymentMethod) }}</dd>
                <dt>Customer</dt><dd><a [routerLink]="['/customers', t.customerId]">{{ t.customerName }}</a></dd>
                <dt>Order</dt>
                <dd>
                  @if (t.orderNumber) { {{ t.orderNumber }}, expected {{ t.orderAmount | currency: currency }} }
                  @else { <span class="muted">No order linked</span> }
                </dd>
                @if (t.submittedOrderRef) { <dt>Reference entered</dt><dd>{{ t.submittedOrderRef }}</dd> }
                @if (t.failureReason) { <dt>Failure reason</dt><dd>{{ t.failureReason }}</dd> }
                <dt>Reconciliation</dt>
                <dd>
                  @if (t.reconciliationStatus) { <app-status-badge [status]="t.reconciliationStatus" /> }
                  @else if (t.status === 'Successful') { <span class="muted">Not checked yet.</span> <a routerLink="/reconciliation">Open reconciliation</a> }
                  @else { <span class="muted">Not applicable, only successful payments are reconciled.</span> }
                </dd>
              </dl>
            </div>
          </div>

          <div class="card">
            <div class="card-head"><h2>History</h2></div>
            <div class="card-body">
              <ul class="timeline">
                <li><strong>Created</strong><span class="cell-sub">{{ t.createdAt | date: 'MMM d, y, h:mm:ss a' }}</span></li>
                <li [class.todo]="!t.processedAt">
                  <strong>{{ t.processedAt ? (t.status === 'Failed' ? 'Failed' : 'Processed') : 'Awaiting settlement' }}</strong>
                  @if (t.processedAt) { <span class="cell-sub">{{ t.processedAt | date: 'MMM d, y, h:mm:ss a' }}</span> }
                </li>
                <li [class.todo]="t.reconciliationStatus !== 'Reconciled'">
                  <strong>{{ t.reconciliationStatus === 'Reconciled' ? 'Reconciled' : 'Not reconciled' }}</strong>
                </li>
              </ul>
            </div>
          </div>
        </div>
      } @else if (!error) {
        <div class="loading">Loading transaction...</div>
      }
    </div>
  `
})
export class TransactionDetailsComponent implements OnInit {
  private route = inject(ActivatedRoute);
  private api = inject(TransactionService);
  private payments = inject(PaymentService);
  private toast = inject(ToastService);

  currency = environment.currency;
  t?: Transaction;
  error = '';
  busy = false;

  ngOnInit(): void {
    this.api.get(Number(this.route.snapshot.paramMap.get('id'))).subscribe({
      next: t => (this.t = t),
      error: err => (this.error = errorMessage(err))
    });
  }

  label(value: string): string {
    return value.replace(/([a-z])([A-Z])/g, '$1 $2');
  }

  resolve(outcome: 'Successful' | 'Failed'): void {
    if (!this.t) return;
    this.busy = true;
    this.payments.resolve(this.t.id, outcome).subscribe({
      next: t => {
        this.t = t;
        this.busy = false;
        this.toast.success(`Transaction marked ${outcome.toLowerCase()}.`);
      },
      error: err => {
        this.busy = false;
        this.toast.error(errorMessage(err));
      }
    });
  }
}
