import { Component, computed, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet, NavigationEnd } from '@angular/router';
import { filter } from 'rxjs';
import { AuthService } from '../core/auth.service';
import { ToastService } from '../core/toast.service';

interface NavItem { path: string; label: string; icon: string; }

@Component({
  selector: 'app-layout',
  standalone: true,
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  template: `
    <div class="shell">
      <aside class="sidebar" [class.open]="menuOpen">
        <div class="brand"><span class="logo">P</span> PayFlow</div>

        <nav class="nav" aria-label="Main">
          @for (item of nav; track item.path) {
            <a [routerLink]="item.path" routerLinkActive="active">
              <svg viewBox="0 0 24 24" aria-hidden="true"><path [attr.d]="item.icon" /></svg>
              {{ item.label }}
            </a>
          }
        </nav>

        <div class="sidebar-foot">
          <div class="user-line">
            <div class="avatar">{{ initials() }}</div>
            <div>
              <strong>{{ auth.user()?.fullName }}</strong>
              <span>{{ auth.user()?.email }}</span>
            </div>
          </div>
          <button class="signout" type="button" (click)="auth.logout()">
            <svg viewBox="0 0 24 24" aria-hidden="true"><path d="M9 21H5a2 2 0 01-2-2V5a2 2 0 012-2h4M16 17l5-5-5-5M21 12H9" /></svg>
            Sign out
          </button>
        </div>
      </aside>

      <div class="main">
        <header class="topbar">
          <button class="icon-btn" type="button" aria-label="Open menu" (click)="menuOpen = !menuOpen">&#9776;</button>
          <div class="brand"><span class="logo">P</span> PayFlow</div>
        </header>
        <router-outlet />
      </div>
    </div>

    <div class="toast-stack" aria-live="polite">
      @for (t of toast.toasts(); track t.id) {
        <div class="toast" [class.error]="t.kind === 'error'" (click)="toast.dismiss(t.id)">{{ t.message }}</div>
      }
    </div>
  `
})
export class LayoutComponent {
  auth = inject(AuthService);
  toast = inject(ToastService);
  private router = inject(Router);

  menuOpen = false;

  nav: NavItem[] = [
    { path: '/dashboard', label: 'Dashboard', icon: 'M3 3h8v8H3zM13 3h8v5h-8zM13 10h8v11h-8zM3 13h8v8H3z' },
    { path: '/customers', label: 'Customers', icon: 'M16 21v-2a4 4 0 00-4-4H6a4 4 0 00-4 4v2M9 11a4 4 0 100-8 4 4 0 000 8zM22 21v-2a4 4 0 00-3-3.87M16 3.13a4 4 0 010 7.75' },
    { path: '/orders', label: 'Orders', icon: 'M6 2L3 6v14a2 2 0 002 2h14a2 2 0 002-2V6l-3-4zM3 6h18M16 10a4 4 0 01-8 0' },
    { path: '/payments', label: 'Simulate payment', icon: 'M2 5h20v14H2zM2 10h20M6 15h4' },
    { path: '/transactions', label: 'Transactions', icon: 'M17 3l4 4-4 4M21 7H8M7 21l-4-4 4-4M3 17h13' },
    { path: '/reconciliation', label: 'Reconciliation', icon: 'M9 11l3 3L22 4M21 12v7a2 2 0 01-2 2H5a2 2 0 01-2-2V5a2 2 0 012-2h11' }
  ];

  initials = computed(() =>
    (this.auth.user()?.fullName ?? '?').split(' ').filter(Boolean).slice(0, 2).map(p => p[0].toUpperCase()).join('')
  );

  constructor() {
    // Close the mobile menu after navigating.
    this.router.events.pipe(filter(e => e instanceof NavigationEnd)).subscribe(() => (this.menuOpen = false));
  }
}
