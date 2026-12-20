import { AfterViewInit, Component, ElementRef, OnDestroy, OnInit, ViewChild, inject } from '@angular/core';
import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { Chart, registerables } from 'chart.js';
import { DashboardService } from '../../core/api.services';
import { DashboardSummary, RevenuePoint, StatusCount } from '../../core/models';
import { errorMessage } from '../../core/http-utils';
import { environment } from '../../../environments/environment';
import { TransactionTableComponent } from '../../shared/transaction-table.component';

Chart.register(...registerables);

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [CurrencyPipe, DecimalPipe, RouterLink, TransactionTableComponent],
  template: `
    <div class="page">
      <div class="page-header">
        <div>
          <h1>Dashboard</h1>
          <p>Payment activity across your business, straight from the database.</p>
        </div>
        <a class="btn btn-primary" routerLink="/payments">Simulate a payment</a>
      </div>

      @if (error) { <div class="alert alert-error">{{ error }}</div> }

      <div class="stats">
        <div class="stat hero">
          <div class="label">Successful revenue</div>
          <div class="value">{{ summary ? (summary.totalSuccessfulAmount | currency: currency) : '...' }}</div>
          <div class="hint">{{ summary?.successfulTransactions ?? 0 }} successful payments</div>
        </div>
        <div class="stat">
          <div class="label">Total transactions</div>
          <div class="value">{{ summary ? (summary.totalTransactions | number) : '...' }}</div>
          <div class="hint">{{ summary?.totalCustomers ?? 0 }} customers, {{ summary?.unpaidOrders ?? 0 }} unpaid orders</div>
        </div>
        <div class="stat tone-ok">
          <div class="label">Successful</div>
          <div class="value">{{ summary?.successfulTransactions ?? '...' }}</div>
          <div class="hint">{{ percent(summary?.successfulTransactions) }} of all transactions</div>
        </div>
        <div class="stat tone-bad">
          <div class="label">Failed</div>
          <div class="value">{{ summary?.failedTransactions ?? '...' }}</div>
          <div class="hint">{{ percent(summary?.failedTransactions) }} of all transactions</div>
        </div>
        <div class="stat tone-wait">
          <div class="label">Pending</div>
          <div class="value">{{ summary?.pendingTransactions ?? '...' }}</div>
          <div class="hint">Waiting to be settled</div>
        </div>
      </div>

      @if (summary && summary.needsReconciliation > 0) {
        <div class="alert alert-info">
          {{ summary.needsReconciliation }} payments still need attention in
          <a routerLink="/reconciliation">Reconciliation</a>.
        </div>
      }

      <div class="grid-chart" style="margin-bottom: 18px">
        <div class="card">
          <div class="card-head">
            <h2>Revenue</h2>
            <div class="range-tabs" role="group" aria-label="Date range">
              @for (d of [7, 14, 30]; track d) {
                <button type="button" [class.on]="days === d" (click)="setDays(d)">{{ d }} days</button>
              }
            </div>
          </div>
          <div class="card-body"><div class="chart-box"><canvas #revenueCanvas aria-label="Daily successful revenue"></canvas></div></div>
        </div>

        <div class="card">
          <div class="card-head"><h2>Transaction status</h2></div>
          <div class="card-body">
            <div class="chart-box" style="height: 190px"><canvas #statusCanvas aria-label="Transactions by status"></canvas></div>
            <div class="legend">
              @for (s of distribution; track s.status) {
                <div>
                  <span><i [style.background]="color(s.status)"></i>{{ s.status }}</span>
                  <span class="num">{{ s.count }} ({{ s.amount | currency: currency }})</span>
                </div>
              }
            </div>
          </div>
        </div>
      </div>

      <div class="card">
        <div class="card-head">
          <h2>Recent transactions</h2>
          <a routerLink="/transactions">View all</a>
        </div>
        @if (summary) { <app-transaction-table [rows]="summary.recentTransactions" /> }
        @else { <div class="loading">Loading...</div> }
      </div>
    </div>
  `
})
export class DashboardComponent implements OnInit, AfterViewInit, OnDestroy {
  private api = inject(DashboardService);

  @ViewChild('revenueCanvas') revenueCanvas?: ElementRef<HTMLCanvasElement>;
  @ViewChild('statusCanvas') statusCanvas?: ElementRef<HTMLCanvasElement>;

  currency = environment.currency;
  summary?: DashboardSummary;
  revenue: RevenuePoint[] = [];
  distribution: StatusCount[] = [];
  days = 14;
  error = '';

  private viewReady = false;
  private revenueChart?: Chart;
  private statusChart?: Chart;

  ngOnInit(): void {
    forkJoin({
      summary: this.api.summary(),
      revenue: this.api.revenue(this.days),
      distribution: this.api.statusDistribution()
    }).subscribe({
      next: r => {
        this.summary = r.summary;
        this.revenue = r.revenue;
        this.distribution = r.distribution;
        this.drawCharts();
      },
      error: err => (this.error = errorMessage(err))
    });
  }

  ngAfterViewInit(): void {
    this.viewReady = true;
    this.drawCharts();
  }

  ngOnDestroy(): void {
    this.revenueChart?.destroy();
    this.statusChart?.destroy();
  }

  setDays(days: number): void {
    this.days = days;
    this.api.revenue(days).subscribe({
      next: data => {
        this.revenue = data;
        this.drawRevenue();
      },
      error: err => (this.error = errorMessage(err))
    });
  }

  percent(count?: number): string {
    const total = this.summary?.totalTransactions ?? 0;
    return total === 0 || count === undefined ? '0%' : `${Math.round((count / total) * 100)}%`;
  }

  color(status: string): string {
    return status === 'Successful' ? '#10b981' : status === 'Failed' ? '#ef4444' : '#f59e0b';
  }

  private drawCharts(): void {
    if (!this.viewReady || !this.summary) return;
    this.drawRevenue();
    this.drawStatus();
  }

  private drawRevenue(): void {
    if (!this.revenueCanvas) return;
    this.revenueChart?.destroy();
    const money = new Intl.NumberFormat(undefined, { style: 'currency', currency: this.currency });

    this.revenueChart = new Chart(this.revenueCanvas.nativeElement, {
      type: 'line',
      data: {
        labels: this.revenue.map(p => new Date(p.date + 'T00:00:00').toLocaleDateString(undefined, { month: 'short', day: 'numeric' })),
        datasets: [{
          label: 'Revenue',
          data: this.revenue.map(p => p.revenue),
          borderColor: '#2563eb',
          backgroundColor: 'rgba(37, 99, 235, 0.10)',
          fill: true,
          tension: 0.3,
          pointRadius: 3,
          pointBackgroundColor: '#2563eb'
        }]
      },
      options: {
        responsive: true,
        maintainAspectRatio: false,
        plugins: {
          legend: { display: false },
          tooltip: { callbacks: { label: ctx => money.format(ctx.parsed.y ?? 0) } }
        },
        scales: {
          x: { grid: { display: false }, ticks: { maxTicksLimit: 8 } },
          y: { beginAtZero: true, ticks: { callback: v => money.format(Number(v)) }, grid: { color: '#eef1f7' } }
        }
      }
    });
  }

  private drawStatus(): void {
    if (!this.statusCanvas) return;
    this.statusChart?.destroy();

    this.statusChart = new Chart(this.statusCanvas.nativeElement, {
      type: 'doughnut',
      data: {
        labels: this.distribution.map(s => s.status),
        datasets: [{
          data: this.distribution.map(s => s.count),
          backgroundColor: this.distribution.map(s => this.color(s.status)),
          borderWidth: 2,
          borderColor: '#ffffff'
        }]
      },
      options: { responsive: true, maintainAspectRatio: false, cutout: '68%', plugins: { legend: { display: false } } }
    });
  }
}
