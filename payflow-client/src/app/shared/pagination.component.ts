import { Component, input, output } from '@angular/core';

@Component({
  selector: 'app-pagination',
  standalone: true,
  template: `
    @if (totalCount() > 0) {
      <div class="pagination">
        <span>Page {{ page() }} of {{ totalPages() }}, {{ totalCount() }} {{ totalCount() === 1 ? 'result' : 'results' }}</span>
        <div class="pager">
          <button class="btn btn-secondary btn-sm" [disabled]="page() <= 1" (click)="pageChange.emit(page() - 1)">Previous</button>
          <button class="btn btn-secondary btn-sm" [disabled]="page() >= totalPages()" (click)="pageChange.emit(page() + 1)">Next</button>
        </div>
      </div>
    }
  `
})
export class PaginationComponent {
  page = input.required<number>();
  totalPages = input.required<number>();
  totalCount = input.required<number>();
  pageChange = output<number>();
}
