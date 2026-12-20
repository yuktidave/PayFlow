import { Component, inject } from '@angular/core';
import { FormsModule, NgForm } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth.service';
import { errorMessage } from '../../core/http-utils';

@Component({
  selector: 'app-register',
  standalone: true,
  imports: [FormsModule, RouterLink],
  template: `
    <div class="auth">
      <aside class="auth-brand">
        <div class="brand"><span class="logo">P</span> PayFlow</div>
        <h1>Set up your payment desk in a minute.</h1>
        <p>Add customers, create orders, simulate payments and reconcile everything in one place. PayFlow is an educational simulation: no real money moves.</p>
      </aside>

      <main class="auth-panel">
        <form class="auth-card" #f="ngForm" (ngSubmit)="submit(f)" novalidate>
          <h2>Create your account</h2>
          <p class="sub">Free to use. Takes under a minute.</p>

          @if (error) { <div class="alert alert-error" role="alert">{{ error }}</div> }

          <div class="field">
            <label for="fullName">Full name</label>
            <input id="fullName" name="fullName" [(ngModel)]="fullName" required minlength="2" maxlength="100" autocomplete="name">
            @if (f.submitted && f.controls['fullName']?.invalid) { <span class="field-error">Enter your name (at least 2 characters).</span> }
          </div>

          <div class="field">
            <label for="email">Email</label>
            <input id="email" name="email" type="email" [(ngModel)]="email" required email autocomplete="username">
            @if (f.submitted && f.controls['email']?.invalid) { <span class="field-error">Enter a valid email address.</span> }
          </div>

          <div class="field">
            <label for="password">Password</label>
            <input id="password" name="password" type="password" [(ngModel)]="password" required minlength="8" autocomplete="new-password">
            <span class="hint">At least 8 characters.</span>
            @if (f.submitted && f.controls['password']?.invalid) { <span class="field-error">Password must be at least 8 characters.</span> }
          </div>

          <div class="field">
            <label for="confirm">Confirm password</label>
            <input id="confirm" name="confirm" type="password" [(ngModel)]="confirm" required autocomplete="new-password">
            @if (f.submitted && confirm !== password) { <span class="field-error">Passwords do not match.</span> }
          </div>

          <button class="btn btn-primary btn-block" type="submit" [disabled]="loading">
            {{ loading ? 'Creating account...' : 'Create account' }}
          </button>
          <p class="auth-foot">Already have an account? <a routerLink="/login">Sign in</a></p>
        </form>
      </main>
    </div>
  `
})
export class RegisterComponent {
  private auth = inject(AuthService);
  private router = inject(Router);

  fullName = '';
  email = '';
  password = '';
  confirm = '';
  loading = false;
  error = '';

  submit(form: NgForm): void {
    if (form.invalid || this.confirm !== this.password) return;
    this.loading = true;
    this.error = '';
    this.auth.register({ fullName: this.fullName, email: this.email, password: this.password }).subscribe({
      next: () => this.router.navigate(['/dashboard']),
      error: err => {
        this.error = errorMessage(err);
        this.loading = false;
      }
    });
  }
}
