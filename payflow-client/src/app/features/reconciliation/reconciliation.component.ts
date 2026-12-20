import { Component, OnInit, inject } from '@angular/core';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { OrderService, ReconciliationService } from '../../core/api.services';
import { Order, Reconciliation, ReconciliationStatus, ReconciliationSummary } from '../../core/models';
import { errorMessage } from '../../core/http-utils';
import { ToastService } from '../../core/toast.service';
import { environment } from '../../../environments/environment';
import { ModalComponent } from '../../shared/modal.component';
import { PaginationComponent } from '../../shared/pagination.component';
import { StatusBadgeComponent } from '../../shared/status-badge.component';

type Dialog = { kind: 'note' | 'link'; rec: Reconciliation } | null;

@Component({
  selector: 'app-reconciliation',
  standalone: true,
  imports: [FormsModule, RouterLink, CurrencyPipe, DatePipe, ModalComponent, PaginationComponent, StatusBadgeComponent],
  template: `
    <div class="page">
      <div class="page-header">
        <div>
          <h1>Reconciliation</h1>
          <p>Check that what you were paid matches what you were owed.</p>
        </div>
        <button class="btn btn-primary" type="button" [disabled]="running" (click)="run()">
          {{ running ? 'Checking...' : 'Check new payments' }}
          @if (summary && summary.awaitingCheck > 0 && !running) { ({{ summary.awaitingCheck }}) }
        </button>
      </div>

      @if (error) { <div class="alert alert-error">{{ error }}</div> }

      <div class="stats">
        <div class="stat"><div class="label">Matched</div><div class="value">{{ summary?.matched ?? '...' }}</div><div class="hint">Ready to reconcile</div></div>
        <div class="stat tone-wait"><div class="label">Amount mismatch</div><div class="value">{{ summary?.amountMismatch ?? '...' }}</div><div class="hint">Order and payment differ</div></div>
        <div class="stat tone-bad"><div class="label">Unmatched</div><div class="value">{{ summary?.unmatched ?? '...' }}</div><div class="hint">Payment has no order</div></div>
        <div class="stat"><div class="label">Duplicate</div><div class="value">{{ summary?.duplicate ?? '...' }}</div><div class="hint">Order paid more than once</div></div>
        <div class="stat tone-ok"><div class="label">Reconciled</div><div class="value">{{ summary?.reconciled ?? '...' }}</div><div class="hint">Signed off</div></div>
      </div>

      <div class="grid-chart" style="grid-template-columns: 2.2fr 1fr; align-items: start">
        <div class="card">
          <div class="tabs" role="tablist">
            @for (tab of tabs; track tab.value) {
              <button type="button" role="tab" [class.on]="status === tab.value" (click)="setStatus(tab.value)">{{ tab.label }}</button>
            }
          </div>
          <div class="toolbar">
            <input class="grow" type="search" placeholder="Search by reference, order or customer" [(ngModel)]="search" (ngModelChange)="onSearch()" aria-label="Search reconciliation records">
          </div>

          @if (loading) {
            <div class="loading">Loading...</div>
          } @else if (rows.length === 0) {
            <div class="empty">
              <strong>Nothing here</strong>
              @if (summary && summary.awaitingCheck > 0) { There are {{ summary.awaitingCheck }} new payments to check. Select "Check new payments". }
              @else { No records for this view. }
            </div>
          } @else {
            <div class="table-wrap">
              <table class="data">
                <thead>
                  <tr><th>Payment</th><th>Order</th><th class="num">Expected</th><th class="num">Received</th><th class="num">Difference</th><th>Status</th><th></th></tr>
                </thead>
                <tbody>
                  @for (r of rows; track r.id) {
                    <tr>
                      <td>
                        <a class="ref" [routerLink]="['/transactions', r.transactionId]">{{ r.referenceId }}</a>
                        <span class="cell-sub">{{ r.customerName }}, {{ r.transactionDate | date: 'MMM d' }}</span>
                      </td>
                      <td>
                        @if (r.orderNumber) { {{ r.orderNumber }} }
                        @else {
                          <span class="muted">No order</span>
                          @if (r.submittedOrderRef) { <span class="cell-sub">Payer wrote "{{ r.submittedOrderRef }}"</span> }
                        }
                      </td>
                      <td class="num">{{ r.expectedAmount !== null ? (r.expectedAmount | currency: currency) : '-' }}</td>
                      <td class="num amount">{{ r.receivedAmount | currency: currency }}</td>
                      <td class="num">
                        @if (r.difference === null) { - }
                        @else if (r.difference === 0) { <span class="muted">0.00</span> }
                        @else { <span [class]="(r.difference ?? 0) > 0 ? 'diff-pos' : 'diff-neg'">{{ (r.difference ?? 0) > 0 ? '+' : '' }}{{ r.difference | currency: currency }}</span> }
                      </td>
                      <td>
                        <app-status-badge [status]="r.status" />
                        @if (r.reconciledBy) { <span class="cell-sub">by {{ r.reconciledBy }}</span> }
                      </td>
                      <td class="actions">
                        @switch (r.status) {
                          @case ('Matched') { <button class="btn btn-primary btn-sm" type="button" (click)="reconcile(r)">Reconcile</button> }
                          @case ('AmountMismatch') { <button class="btn btn-secondary btn-sm" type="button" (click)="openNote(r)">Accept with note</button> }
                          @case ('Unmatched') { <button class="btn btn-secondary btn-sm" type="button" (click)="openLink(r)">Link to order</button> }
                        }
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
          }
          <app-pagination [page]="page" [totalPages]="totalPages" [totalCount]="totalCount" (pageChange)="goTo($event)" />
        </div>

        <div class="card">
          <div class="card-head"><h2>How payments are checked</h2></div>
          <div class="card-body">
            <ul class="rule-list">
              <li><app-status-badge status="Matched" /><span>Order found and the amounts are equal.</span></li>
              <li><app-status-badge status="AmountMismatch" /><span>Order found but the amounts differ. A note is required to accept it.</span></li>
              <li><app-status-badge status="Unmatched" /><span>No order. Link it to one before reconciling.</span></li>
              <li><app-status-badge status="Duplicate" /><span>An earlier successful payment already covers the order.</span></li>
            </ul>
            <p class="hint" style="margin-top: 14px">Only successful payments are checked. Failed and pending payments can never be reconciled.</p>
          </div>
        </div>
      </div>
    </div>

    @if (dialog?.kind === 'note') {
      <app-modal title="Accept amount difference" (closed)="dialog = null">
        <div class="modal-body">
          @if (dialogError) { <div class="alert alert-error">{{ dialogError }}</div> }
          <p style="margin-bottom: 14px">
            Expected {{ dialog!.rec.expectedAmount | currency: currency }}, received {{ dialog!.rec.receivedAmount | currency: currency }}.
            Explain why this is acceptable.
          </p>
          <div class="field" style="margin-bottom: 0">
            <label for="notes">Note</label>
            <textarea id="notes" rows="3" maxlength="250" [(ngModel)]="notes" placeholder="For example: customer added a tip"></textarea>
          </div>
        </div>
        <div class="modal-foot">
          <button class="btn btn-secondary" type="button" (click)="dialog = null">Cancel</button>
          <button class="btn btn-primary" type="button" [disabled]="busy" (click)="submitNote()">Reconcile with note</button>
        </div>
      </app-modal>
    }

    @if (dialog?.kind === 'link') {
      <app-modal title="Link payment to an order" (closed)="dialog = null">
        <div class="modal-body">
          @if (dialogError) { <div class="alert alert-error">{{ dialogError }}</div> }
          <p style="margin-bottom: 14px">
            Payment of {{ dialog!.rec.receivedAmount | currency: currency }} from {{ dialog!.rec.customerName }} has no order.
          </p>
          <div class="field" style="margin-bottom: 0">
            <label for="linkOrder">Unpaid order</label>
            <select id="linkOrder" [(ngModel)]="linkOrderId">
              <option [ngValue]="null" disabled>Select an order</option>
              @for (o of unpaidOrders; track o.id) {
                <option [ngValue]="o.id">{{ o.orderNumber }} - {{ o.customerName }} - {{ o.amount | currency: currency }}</option>
              }
            </select>
            @if (unpaidOrders.length === 0) { <span class="hint">There are no unpaid orders to link.</span> }
          </div>
        </div>
        <div class="modal-foot">
          <button class="btn btn-secondary" type="button" (click)="dialog = null">Cancel</button>
          <button class="btn btn-primary" type="button" [disabled]="busy || !linkOrderId" (click)="submitLink()">Link order</button>
        </div>
      </app-modal>
    }
  `
})
export class ReconciliationComponent implements OnInit {
  private api = inject(ReconciliationService);
  private ordersApi = inject(OrderService);
  private toast = inject(ToastService);

  currency = environment.currency;
  tabs: { value: ReconciliationStatus | ''; label: string }[] = [
    { value: '', label: 'All' },
    { value: 'Matched', label: 'Matched' },
    { value: 'AmountMismatch', label: 'Amount mismatch' },
    { value: 'Unmatched', label: 'Unmatched' },
    { value: 'Duplicate', label: 'Duplicate' },
    { value: 'Reconciled', label: 'Reconciled' }
  ];

  summary?: ReconciliationSummary;
  rows: Reconciliation[] = [];
  status: ReconciliationStatus | '' = '';
  search = '';
  page = 1;
  totalPages = 0;
  totalCount = 0;
  loading = true;
  running = false;
  error = '';

  dialog: Dialog = null;
  dialogError = '';
  notes = '';
  linkOrderId: number | null = null;
  unpaidOrders: Order[] = [];
  busy = false;

  private searchTimer?: ReturnType<typeof setTimeout>;

  ngOnInit(): void {
    this.refresh();
  }

  refresh(): void {
    this.loadSummary();
    this.loadRows();
  }

  private loadSummary(): void {
    this.api.summary().subscribe({ next: s => (this.summary = s), error: err => (this.error = errorMessage(err)) });
  }

  private loadRows(): void {
    this.loading = true;
    this.api.list(this.status, this.search, this.page).subscribe({
      next: r => {
        this.rows = r.items;
        this.totalPages = r.totalPages;
        this.totalCount = r.totalCount;
        this.loading = false;
      },
      error: err => {
        this.error = errorMessage(err);
        this.loading = false;
      }
    });
  }

  setStatus(status: ReconciliationStatus | ''): void {
    this.status = status;
    this.page = 1;
    this.loadRows();
  }

  onSearch(): void {
    clearTimeout(this.searchTimer);
    this.searchTimer = setTimeout(() => {
      this.page = 1;
      this.loadRows();
    }, 300);
  }

  goTo(page: number): void {
    this.page = page;
    this.loadRows();
  }

  run(): void {
    this.running = true;
    this.api.run().subscribe({
      next: r => {
        this.running = false;
        this.toast.success(r.processed === 0
          ? 'No new payments to check.'
          : `Checked ${r.processed} payments: ${r.matched} matched, ${r.amountMismatch} mismatched, ${r.unmatched} unmatched, ${r.duplicate} duplicates.`);
        this.refresh();
      },
      error: err => {
        this.running = false;
        this.toast.error(errorMessage(err));
      }
    });
  }

  reconcile(rec: Reconciliation): void {
    this.api.reconcile(rec.transactionId, null).subscribe({
      next: () => {
        this.toast.success(`${rec.referenceId} reconciled.`);
        this.refresh();
      },
      error: err => this.toast.error(errorMessage(err))
    });
  }

  openNote(rec: Reconciliation): void {
    this.notes = '';
    this.dialogError = '';
    this.dialog = { kind: 'note', rec };
  }

  submitNote(): void {
    if (!this.dialog) return;
    this.busy = true;
    const rec = this.dialog.rec;
    this.api.reconcile(rec.transactionId, this.notes.trim() || null).subscribe({
      next: () => {
        this.busy = false;
        this.dialog = null;
        this.toast.success(`${rec.referenceId} reconciled with a note.`);
        this.refresh();
      },
      error: err => {
        this.busy = false;
        this.dialogError = errorMessage(err);
      }
    });
  }

  openLink(rec: Reconciliation): void {
    this.linkOrderId = null;
    this.dialogError = '';
    this.dialog = { kind: 'link', rec };
    this.ordersApi.list({ status: 'Unpaid', page: 1, pageSize: 100 }).subscribe(r => (this.unpaidOrders = r.items));
  }

  submitLink(): void {
    if (!this.dialog || !this.linkOrderId) return;
    this.busy = true;
    const rec = this.dialog.rec;
    this.api.linkOrder(rec.transactionId, this.linkOrderId).subscribe({
      next: result => {
        this.busy = false;
        this.dialog = null;
        this.toast.success(`Linked. The payment is now ${result.status === 'AmountMismatch' ? 'an amount mismatch' : result.status.toLowerCase()}.`);
        this.refresh();
      },
      error: err => {
        this.busy = false;
        this.dialogError = errorMessage(err);
      }
    });
  }
}
