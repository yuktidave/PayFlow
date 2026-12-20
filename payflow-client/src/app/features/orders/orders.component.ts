import { Component, OnInit, inject } from '@angular/core';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { OrderService } from '../../core/api.services';
import { Order, OrderStatus } from '../../core/models';
import { errorMessage } from '../../core/http-utils';
import { ToastService } from '../../core/toast.service';
import { environment } from '../../../environments/environment';
import { PaginationComponent } from '../../shared/pagination.component';
import { StatusBadgeComponent } from '../../shared/status-badge.component';

@Component({
  selector: 'app-orders',
  standalone: true,
  imports: [FormsModule, RouterLink, CurrencyPipe, DatePipe, PaginationComponent, StatusBadgeComponent],
  template: `
    <div class="page">
      <div class="page-header">
        <div>
          <h1>Orders</h1>
          <p>Everything customers owe you, and whether it has been paid.</p>
        </div>
        <a class="btn btn-primary" routerLink="/orders/new">Create order</a>
      </div>

      @if (error) { <div class="alert alert-error">{{ error }}</div> }

      <div class="card">
        <div class="toolbar">
          <input class="grow" type="search" placeholder="Search by order number or customer" [(ngModel)]="search" (ngModelChange)="onSearch()" aria-label="Search orders">
          <select [(ngModel)]="status" (ngModelChange)="applyFilter()" aria-label="Filter by status">
            <option value="">All statuses</option>
            <option value="Unpaid">Unpaid</option>
            <option value="Paid">Paid</option>
            <option value="Cancelled">Cancelled</option>
          </select>
        </div>

        @if (loading) {
          <div class="loading">Loading orders...</div>
        } @else if (orders.length === 0) {
          <div class="empty"><strong>No orders found</strong>Change the filters or create a new order.</div>
        } @else {
          <div class="table-wrap">
            <table class="data">
              <thead>
                <tr><th>Order</th><th>Customer</th><th>Created</th><th class="num">Amount</th><th>Status</th><th></th></tr>
              </thead>
              <tbody>
                @for (o of orders; track o.id) {
                  <tr>
                    <td><span class="ref">{{ o.orderNumber }}</span>@if (o.description) { <span class="cell-sub">{{ o.description }}</span> }</td>
                    <td><a [routerLink]="['/customers', o.customerId]">{{ o.customerName }}</a></td>
                    <td class="nowrap">{{ o.createdAt | date: 'MMM d, y' }}</td>
                    <td class="num amount">{{ o.amount | currency: currency }}</td>
                    <td><app-status-badge [status]="o.status" /></td>
                    <td class="actions">
                      @if (o.status === 'Unpaid') {
                        <a class="btn btn-secondary btn-sm" routerLink="/payments" [queryParams]="{ orderId: o.id }">Pay</a>
                        <button class="btn btn-quiet btn-sm" type="button" (click)="cancel(o)">Cancel</button>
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
    </div>
  `
})
export class OrdersComponent implements OnInit {
  private api = inject(OrderService);
  private toast = inject(ToastService);

  currency = environment.currency;
  orders: Order[] = [];
  search = '';
  status: OrderStatus | '' = '';
  page = 1;
  totalPages = 0;
  totalCount = 0;
  loading = true;
  error = '';

  private searchTimer?: ReturnType<typeof setTimeout>;

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading = true;
    this.api.list({ search: this.search, status: this.status, page: this.page }).subscribe({
      next: r => {
        this.orders = r.items;
        this.totalPages = r.totalPages;
        this.totalCount = r.totalCount;
        this.loading = false;
        this.error = '';
      },
      error: err => {
        this.error = errorMessage(err);
        this.loading = false;
      }
    });
  }

  onSearch(): void {
    clearTimeout(this.searchTimer);
    this.searchTimer = setTimeout(() => this.applyFilter(), 300);
  }

  applyFilter(): void {
    this.page = 1;
    this.load();
  }

  goTo(page: number): void {
    this.page = page;
    this.load();
  }

  cancel(order: Order): void {
    if (!confirm(`Cancel order ${order.orderNumber}?`)) return;
    this.api.cancel(order.id).subscribe({
      next: () => {
        this.toast.success('Order cancelled.');
        this.load();
      },
      error: err => this.toast.error(errorMessage(err))
    });
  }
}
