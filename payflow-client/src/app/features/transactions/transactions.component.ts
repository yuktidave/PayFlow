import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TransactionService } from '../../core/api.services';
import { Transaction, TransactionStatus } from '../../core/models';
import { errorMessage } from '../../core/http-utils';
import { PaginationComponent } from '../../shared/pagination.component';
import { TransactionTableComponent } from '../../shared/transaction-table.component';

@Component({
  selector: 'app-transactions',
  standalone: true,
  imports: [FormsModule, PaginationComponent, TransactionTableComponent],
  template: `
    <div class="page">
      <div class="page-header">
        <div><h1>Transactions</h1><p>Every simulated payment, newest first.</p></div>
      </div>

      @if (error) { <div class="alert alert-error">{{ error }}</div> }

      <div class="card">
        <div class="toolbar">
          <input class="grow" type="search" placeholder="Search by reference, ID, order or customer" [(ngModel)]="search" (ngModelChange)="onSearch()" aria-label="Search transactions">
          <select [(ngModel)]="status" (ngModelChange)="applyFilter()" aria-label="Filter by status">
            <option value="">All statuses</option>
            <option value="Successful">Successful</option>
            <option value="Failed">Failed</option>
            <option value="Pending">Pending</option>
          </select>
          <span class="date-pair">
            <input type="date" [(ngModel)]="from" (ngModelChange)="applyFilter()" aria-label="From date">
            to
            <input type="date" [(ngModel)]="to" (ngModelChange)="applyFilter()" aria-label="To date">
          </span>
          @if (search || status || from || to) {
            <button class="btn btn-quiet btn-sm" type="button" (click)="clear()">Clear filters</button>
          }
        </div>

        @if (loading) { <div class="loading">Loading transactions...</div> }
        @else { <app-transaction-table [rows]="rows" /> }

        <app-pagination [page]="page" [totalPages]="totalPages" [totalCount]="totalCount" (pageChange)="goTo($event)" />
      </div>
    </div>
  `
})
export class TransactionsComponent implements OnInit {
  private api = inject(TransactionService);

  rows: Transaction[] = [];
  search = '';
  status: TransactionStatus | '' = '';
  from = '';
  to = '';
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
    this.api.list({ search: this.search, status: this.status, from: this.from, to: this.to, page: this.page }).subscribe({
      next: r => {
        this.rows = r.items;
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

  clear(): void {
    this.search = '';
    this.status = '';
    this.from = '';
    this.to = '';
    this.applyFilter();
  }

  goTo(page: number): void {
    this.page = page;
    this.load();
  }
}
