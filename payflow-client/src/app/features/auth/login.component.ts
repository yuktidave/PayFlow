import { Component, inject } from '@angular/core';
import { FormsModule, NgForm } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth.service';
import { errorMessage } from '../../core/http-utils';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [FormsModule, RouterLink],
  template: `
    <div class="auth">
      <aside class="auth-brand">
        <div class="brand"><span class="logo">P</span> PayFlow</div>
        <h1>Know where every payment went.</h1>
        <p>Track customer payments, match them to orders, and catch the ones that do not add up.</p>
        <div class="ledger" aria-hidden="true">
          <div class="ledger-row"><div><b>Bluebird Bakery</b><br><span>Order matched, $240.00 received</span></div><span class="badge badge-matched">Matched</span></div>
          <div class="ledger-row"><div><b>Ridgeway Bike Co.</b><br><span>Expected $120.00, received $135.00</span></div><span class="badge badge-amountmismatch">Amount mismatch</span></div>
          <div class="ledger-row"><div><b>Unknown payer</b><br><span>$55.00 with no order reference</span></div><span class="badge badge-unmatched">Unmatched</span></div>
        </div>
      </aside>

      <main class="auth-panel">
        <form class="auth-card" #f="ngForm" (ngSubmit)="submit(f)" novalidate>
          <h2>Sign in to PayFlow</h2>
          <p class="sub">Welcome back. Enter your details to continue.</p>

          @if (error) { <div class="alert alert-error" role="alert">{{ error }}</div> }

          <div class="field">
            <label for="email">Email</label>
            <input id="email" name="email" type="email" [(ngModel)]="email" required email autocomplete="username" placeholder="you@business.com">
            @if (f.submitted && f.controls['email']?.invalid) { <span class="field-error">Enter a valid email address.</span> }
          </div>

          <div class="field">
            <label for="password">Password</label>
            <input id="password" name="password" type="password" [(ngModel)]="password" required autocomplete="current-password">
            @if (f.submitted && f.controls['password']?.invalid) { <span class="field-error">Enter your password.</span> }
          </div>

          <button class="btn btn-primary btn-block" type="submit" [disabled]="loading">
            {{ loading ? 'Signing in...' : 'Sign in' }}
          </button>

          <p class="auth-foot">New to PayFlow? <a routerLink="/register">Create an account</a></p>

          <div class="demo-box">
            Demo account: demo&#64;payflow.test / Demo&#64;1234
            <br><button class="btn btn-secondary btn-sm" type="button" (click)="useDemo()">Fill demo credentials</button>
          </div>
        </form>
      </main>
    </div>
  `
})
export class LoginComponent {
  private auth = inject(AuthService);
  private router = inject(Router);

  email = '';
  password = '';
  loading = false;
  error = '';

  useDemo(): void {
    this.email = 'demo@payflow.test';
    this.password = 'Demo@1234';
  }

  submit(form: NgForm): void {
    if (form.invalid) return;
    this.loading = true;
    this.error = '';
    this.auth.login({ email: this.email, password: this.password }).subscribe({
      next: () => this.router.navigate(['/dashboard']),
      error: err => {
        this.error = errorMessage(err);
        this.loading = false;
      }
    });
  }
}
