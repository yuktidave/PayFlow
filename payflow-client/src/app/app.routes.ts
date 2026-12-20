import { Routes } from '@angular/router';
import { authGuard, guestGuard } from './core/guards';

export const routes: Routes = [
  {
    path: 'login',
    canActivate: [guestGuard],
    loadComponent: () => import('./features/auth/login.component').then(m => m.LoginComponent)
  },
  {
    path: 'register',
    canActivate: [guestGuard],
    loadComponent: () => import('./features/auth/register.component').then(m => m.RegisterComponent)
  },
  {
    path: '',
    canActivate: [authGuard],
    loadComponent: () => import('./layout/layout.component').then(m => m.LayoutComponent),
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
      { path: 'dashboard', title: 'Dashboard', loadComponent: () => import('./features/dashboard/dashboard.component').then(m => m.DashboardComponent) },
      { path: 'customers', title: 'Customers', loadComponent: () => import('./features/customers/customers.component').then(m => m.CustomersComponent) },
      { path: 'customers/:id', title: 'Customer', loadComponent: () => import('./features/customers/customer-details.component').then(m => m.CustomerDetailsComponent) },
      { path: 'orders', title: 'Orders', loadComponent: () => import('./features/orders/orders.component').then(m => m.OrdersComponent) },
      { path: 'orders/new', title: 'Create order', loadComponent: () => import('./features/orders/order-create.component').then(m => m.OrderCreateComponent) },
      { path: 'payments', title: 'Payment simulation', loadComponent: () => import('./features/payments/payments.component').then(m => m.PaymentsComponent) },
      { path: 'transactions', title: 'Transactions', loadComponent: () => import('./features/transactions/transactions.component').then(m => m.TransactionsComponent) },
      { path: 'transactions/:id', title: 'Transaction', loadComponent: () => import('./features/transactions/transaction-details.component').then(m => m.TransactionDetailsComponent) },
      { path: 'reconciliation', title: 'Reconciliation', loadComponent: () => import('./features/reconciliation/reconciliation.component').then(m => m.ReconciliationComponent) }
    ]
  },
  { path: '**', redirectTo: '' }
];
