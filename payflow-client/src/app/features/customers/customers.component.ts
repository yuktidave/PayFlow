import { Component, OnInit, inject } from '@angular/core';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { FormsModule, NgForm } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { CustomerService } from '../../core/api.services';
import { Customer } from '../../core/models';
import { errorMessage } from '../../core/http-utils';
import { ToastService } from '../../core/toast.service';
import { environment } from '../../../environments/environment';
import { ModalComponent } from '../../shared/modal.component';
import { PaginationComponent } from '../../shared/pagination.component';

@Component({
  selector: 'app-customers',
  standalone: true,
  imports: [FormsModule, RouterLink, CurrencyPipe, DatePipe, ModalComponent, PaginationComponent],
  template: `
    <div class="page">
      <div class="page-header">
        <div>
          <h1>Customers</h1>
          <p>The people and businesses you invoice.</p>
        </div>
        <button class="btn btn-primary" type="button" (click)="openForm()">Add customer</button>
      </div>

      @if (error) { <div class="alert alert-error">{{ error }}</div> }

      <div class="card">
        <div class="toolbar">
          <input class="grow" type="search" placeholder="Search by name, email or phone" [(ngModel)]="search" (ngModelChange)="onSearch()" aria-label="Search customers">
        </div>

        @if (loading) {
          <div class="loading">Loading customers...</div>
        } @else if (customers.length === 0) {
          <div class="empty">
            <strong>{{ search ? 'No customers match your search' : 'No customers yet' }}</strong>
            {{ search ? 'Try a different name or email.' : 'Add your first customer to start creating orders.' }}
          </div>
        } @else {
          <div class="table-wrap">
            <table class="data">
              <thead>
                <tr><th>Customer</th><th>Phone</th><th>Customer since</th><th class="num">Orders</th><th class="num">Total paid</th><th></th></tr>
              </thead>
              <tbody>
                @for (c of customers; track c.id) {
                  <tr>
                    <td><a [routerLink]="['/customers', c.id]"><strong>{{ c.fullName }}</strong></a><span class="cell-sub">{{ c.email }}</span></td>
                    <td>{{ c.phone || '-' }}</td>
                    <td class="nowrap">{{ c.createdAt | date: 'MMM d, y' }}</td>
                    <td class="num">{{ c.orderCount }}</td>
                    <td class="num amount">{{ c.totalPaid | currency: currency }}</td>
                    <td class="actions">
                      <button class="btn btn-quiet btn-sm" type="button" (click)="openForm(c)">Edit</button>
                      <button class="btn btn-quiet btn-sm" type="button" (click)="remove(c)">Delete</button>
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

    @if (formOpen) {
      <app-modal [title]="editing ? 'Edit customer' : 'Add customer'" (closed)="formOpen = false">
        <form #f="ngForm" (ngSubmit)="save(f)" novalidate>
          <div class="modal-body">
            @if (formError) { <div class="alert alert-error">{{ formError }}</div> }
            <div class="field">
              <label for="fullName">Name</label>
              <input id="fullName" name="fullName" [(ngModel)]="model.fullName" required minlength="2" maxlength="100">
              @if (f.submitted && f.controls['fullName']?.invalid) { <span class="field-error">Enter a name (at least 2 characters).</span> }
            </div>
            <div class="field">
              <label for="email">Email</label>
              <input id="email" name="email" type="email" [(ngModel)]="model.email" required email maxlength="150">
              @if (f.submitted && f.controls['email']?.invalid) { <span class="field-error">Enter a valid email address.</span> }
            </div>
            <div class="field" style="margin-bottom: 0">
              <label for="phone">Phone (optional)</label>
              <input id="phone" name="phone" [(ngModel)]="model.phone" maxlength="20">
            </div>
          </div>
          <div class="modal-foot">
            <button class="btn btn-secondary" type="button" (click)="formOpen = false">Cancel</button>
            <button class="btn btn-primary" type="submit" [disabled]="saving">{{ saving ? 'Saving...' : 'Save customer' }}</button>
          </div>
        </form>
      </app-modal>
    }
  `
})
export class CustomersComponent implements OnInit {
  private api = inject(CustomerService);
  private toast = inject(ToastService);

  currency = environment.currency;
  customers: Customer[] = [];
  search = '';
  page = 1;
  totalPages = 0;
  totalCount = 0;
  loading = true;
  error = '';

  formOpen = false;
  editing: Customer | null = null;
  model = { fullName: '', email: '', phone: '' };
  saving = false;
  formError = '';

  private searchTimer?: ReturnType<typeof setTimeout>;

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading = true;
    this.api.list(this.search, this.page).subscribe({
      next: r => {
        this.customers = r.items;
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
    clearTimeout(this.searchTimer); // wait until the user stops typing
    this.searchTimer = setTimeout(() => {
      this.page = 1;
      this.load();
    }, 300);
  }

  goTo(page: number): void {
    this.page = page;
    this.load();
  }

  openForm(customer?: Customer): void {
    this.editing = customer ?? null;
    this.model = customer
      ? { fullName: customer.fullName, email: customer.email, phone: customer.phone ?? '' }
      : { fullName: '', email: '', phone: '' };
    this.formError = '';
    this.formOpen = true;
  }

  save(form: NgForm): void {
    if (form.invalid) return;
    this.saving = true;
    this.formError = '';

    const body = { fullName: this.model.fullName, email: this.model.email, phone: this.model.phone.trim() || null };
    const request = this.editing ? this.api.update(this.editing.id, body) : this.api.create(body);

    request.subscribe({
      next: () => {
        this.toast.success(this.editing ? 'Customer updated.' : 'Customer added.');
        this.saving = false;
        this.formOpen = false;
        this.load();
      },
      error: err => {
        this.formError = errorMessage(err);
        this.saving = false;
      }
    });
  }

  remove(customer: Customer): void {
    if (!confirm(`Delete ${customer.fullName}? This cannot be undone.`)) return;
    this.api.delete(customer.id).subscribe({
      next: () => {
        this.toast.success('Customer deleted.');
        this.load();
      },
      error: err => this.toast.error(errorMessage(err))
    });
  }
}
