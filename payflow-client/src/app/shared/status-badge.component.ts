import { Component, computed, input } from '@angular/core';

/** Colour-coded pill for any status value (transaction, order or reconciliation). */
@Component({
  selector: 'app-status-badge',
  standalone: true,
  template: `<span [class]="'badge badge-' + status().toLowerCase()">{{ label() }}</span>`
})
export class StatusBadgeComponent {
  status = input.required<string>();
  label = computed(() => this.status().replace(/([a-z])([A-Z])/g, '$1 $2'));
}
