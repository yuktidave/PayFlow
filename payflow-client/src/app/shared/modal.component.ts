import { Component, input, output } from '@angular/core';

/** Simple dialog. Put the body between the tags; use class "modal-foot" for the button row. */
@Component({
  selector: 'app-modal',
  standalone: true,
  template: `
    <div class="modal-backdrop" (click)="closed.emit()">
      <div class="modal" role="dialog" aria-modal="true" [attr.aria-label]="title()" (click)="$event.stopPropagation()">
        <div class="modal-head">
          <h2>{{ title() }}</h2>
          <button class="icon-btn" type="button" aria-label="Close" (click)="closed.emit()">&times;</button>
        </div>
        <ng-content />
      </div>
    </div>
  `
})
export class ModalComponent {
  title = input('');
  closed = output<void>();
}
