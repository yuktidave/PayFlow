import { Component, OnInit, inject } from '@angular/core';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { CustomerService, OrderService, TransactionService } from '../../core/api.services';
import { Customer, Order, Transaction } from '../../core/models';
import { errorMessage } from '../../core/http-utils';
import { environment } from '../../../environments/environment';
import { StatusBadgeComponent } from '../../shared/status-badge.component';
import { TransactionTableComponent } from '../../shared/transaction-table.component';

@Component({
  selector: 'app-customer-details',
  standalone: true,
  imports: [CurrencyPipe, DatePipe, RouterLink, StatusBadgeComponent, TransactionTableComponent],
  template: `
    <div class="page">
      <a class="back" routerLink="/customers">Back to customers</a>

      @if (error) { <div class="alert alert-error">{{ error }}</div> }

      @if (customer) {
        <div class="page-header">
          <div>
            <h1>{{ customer.fullName }}</h1>
            <p>{{ customer.email }}{{ customer.phone ? ', ' + customer.phone : '' }}</p>
          </div>
          <a class="btn btn-primary" [routerLink]="['/orders/new']" [queryParams]="{ customerId: customer.id }">Create order</a>
        </div>

        <div class="stats">
          <div class="stat"><div class="label">Total paid</div><div class="value">{{ customer.totalPaid | currency: currency }}</div></div>
          <div class="stat"><div class="label">Orders</div><div class="value">{{ customer.orderCount }}</div></div>
          <div class="stat"><div class="label">Customer since</div><div class="value" style="font-size: 20px">{{ customer.createdAt | date: 'MMM d, y' }}</div></div>
        </div>

        <div class="stack">
          <div class="card">
            <div class="card-head"><h2>Orders</h2></div>
            @if (orders.length === 0) {
              <div class="empty"><strong>No orders yet</strong>Create an order for this customer to start tracking payments.</div>
            } @else {
              <div class="table-wrap">
                <table class="data">
                  <thead><tr><th>Order</th><th>Description</th><th>Created</th><th class="num">Amount</th><th>Status</th></tr></thead>
                  <tbody>
                    @for (o of orders; track o.id) {
                      <tr>
                        <td class="ref">{{ o.orderNumber }}</td>
                        <td>{{ o.description || '-' }}</td>
                        <td class="nowrap">{{ o.createdAt | date: 'MMM d, y' }}</td>
                        <td class="num amount">{{ o.amount | currency: currency }}</td>
                        <td><app-status-badge [status]="o.status" /></td>
                      </tr>
                    }
                  </tbody>
                </table>
              </div>
            }
          </div>

          <div class="card">
            <div class="card-head"><h2>Transaction history</h2></div>
            <app-transaction-table [rows]="transactions" [showCustomer]="false" />
          </div>
        </div>
      } @else if (!error) {
        <div class="loading">Loading customer...</div>
      }
    </div>
  `
})
export class CustomerDetailsComponent implements OnInit {
  private route = inject(ActivatedRoute);
  private customers = inject(CustomerService);
  private ordersApi = inject(OrderService);
  private transactionsApi = inject(TransactionService);

  currency = environment.currency;
  customer?: Customer;
  orders: Order[] = [];
  transactions: Transaction[] = [];
  error = '';

  ngOnInit(): void {
    const id = Number(this.route.snapshot.paramMap.get('id'));
    forkJoin({
      customer: this.customers.get(id),
      orders: this.ordersApi.list({ customerId: id, page: 1, pageSize: 50 }),
      transactions: this.transactionsApi.list({ customerId: id, page: 1, pageSize: 50 })
    }).subscribe({
      next: r => {
        this.customer = r.customer;
        this.orders = r.orders.items;
        this.transactions = r.transactions.items;
      },
      error: err => (this.error = errorMessage(err))
    });
  }
}
