import { Component, OnInit, inject } from '@angular/core';
import { FormsModule, NgForm } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { CustomerService, OrderService } from '../../core/api.services';
import { CustomerLookup } from '../../core/models';
import { errorMessage } from '../../core/http-utils';
import { ToastService } from '../../core/toast.service';

@Component({
  selector: 'app-order-create',
  standalone: true,
  imports: [FormsModule, RouterLink],
  template: `
    <div class="page" style="max-width: 640px">
      <a class="back" routerLink="/orders">Back to orders</a>
      <div class="page-header"><div><h1>Create order</h1><p>An order number is generated automatically.</p></div></div>

      <form class="card" #f="ngForm" (ngSubmit)="save(f)" novalidate>
        <div class="card-body">
          @if (error) { <div class="alert alert-error">{{ error }}</div> }

          <div class="field">
            <label for="customer">Customer</label>
            <select id="customer" name="customer" [(ngModel)]="customerId" required>
              <option [ngValue]="null" disabled>Select a customer</option>
              @for (c of customers; track c.id) { <option [ngValue]="c.id">{{ c.fullName }}</option> }
            </select>
            @if (f.submitted && !customerId) { <span class="field-error">Select a customer.</span> }
            @if (customersLoaded && customers.length === 0) {
              <span class="hint">There are no customers yet. <a routerLink="/customers">Add one first.</a></span>
            }
          </div>

          <div class="field">
            <label for="amount">Amount</label>
            <input id="amount" name="amount" type="number" step="0.01" min="0.01" [(ngModel)]="amount" required placeholder="0.00">
            @if (f.submitted && (!amount || amount <= 0)) { <span class="field-error">Enter an amount greater than zero.</span> }
          </div>

          <div class="field" style="margin-bottom: 0">
            <label for="description">Description (optional)</label>
            <textarea id="description" name="description" rows="3" maxlength="250" [(ngModel)]="description" placeholder="What is this order for?"></textarea>
          </div>
        </div>
        <div class="modal-foot">
          <a class="btn btn-secondary" routerLink="/orders">Cancel</a>
          <button class="btn btn-primary" type="submit" [disabled]="saving">{{ saving ? 'Creating...' : 'Create order' }}</button>
        </div>
      </form>
    </div>
  `
})
export class OrderCreateComponent implements OnInit {
  private customersApi = inject(CustomerService);
  private ordersApi = inject(OrderService);
  private router = inject(Router);
  private route = inject(ActivatedRoute);
  private toast = inject(ToastService);

  customers: CustomerLookup[] = [];
  customersLoaded = false;
  customerId: number | null = null;
  amount: number | null = null;
  description = '';
  saving = false;
  error = '';

  ngOnInit(): void {
    const preset = Number(this.route.snapshot.queryParamMap.get('customerId'));
    if (preset) this.customerId = preset;

    this.customersApi.lookup().subscribe({
      next: list => {
        this.customers = list;
        this.customersLoaded = true;
      },
      error: err => (this.error = errorMessage(err))
    });
  }

  save(form: NgForm): void {
    if (!this.customerId || !this.amount || this.amount <= 0) return;
    this.saving = true;
    this.error = '';

    this.ordersApi.create({ customerId: this.customerId, amount: this.amount, description: this.description.trim() || null }).subscribe({
      next: order => {
        this.toast.success(`Order ${order.orderNumber} created.`);
        this.router.navigate(['/orders']);
      },
      error: err => {
        this.error = errorMessage(err);
        this.saving = false;
      }
    });
  }
}
