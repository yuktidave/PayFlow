import { Component, input } from '@angular/core';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { Transaction } from '../core/models';
import { environment } from '../../environments/environment';
import { StatusBadgeComponent } from './status-badge.component';

/** Reusable transactions table (dashboard, transactions page, customer history). */
@Component({
  selector: 'app-transaction-table',
  standalone: true,
  imports: [CurrencyPipe, DatePipe, RouterLink, StatusBadgeComponent],
  template: `
    @if (rows().length === 0) {
      <div class="empty"><strong>No transactions found</strong>Try changing the filters or simulate a payment.</div>
    } @else {
      <div class="table-wrap">
        <table class="data">
          <thead>
            <tr>
              <th>Reference</th>
              @if (showCustomer()) { <th>Customer</th> }
              <th>Order</th>
              <th>Method</th>
              <th>Date</th>
              <th class="num">Amount</th>
              <th>Status</th>
            </tr>
          </thead>
          <tbody>
            @for (t of rows(); track t.id) {
              <tr>
                <td><a class="ref" [routerLink]="['/transactions', t.id]">{{ t.referenceId }}</a></td>
                @if (showCustomer()) { <td>{{ t.customerName }}</td> }
                <td>
                  @if (t.orderNumber) { {{ t.orderNumber }} }
                  @else { <span class="muted">No order</span> }
                </td>
                <td>{{ methodLabel(t.paymentMethod) }}</td>
                <td class="nowrap">{{ t.createdAt | date: 'MMM d, h:mm a' }}</td>
                <td class="num amount">{{ t.amount | currency: currency }}</td>
                <td><app-status-badge [status]="t.status" /></td>
              </tr>
            }
          </tbody>
        </table>
      </div>
    }
  `
})
export class TransactionTableComponent {
  rows = input.required<Transaction[]>();
  showCustomer = input(true);
  currency = environment.currency;

  methodLabel(method: string): string {
    return method.replace(/([a-z])([A-Z])/g, '$1 $2');
  }
}
