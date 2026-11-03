import { Component } from '@angular/core';
import { ToastService } from './toast';

@Component({
  selector: 'app-toast-host',
  template: `
    <div class="toasts">
      @for (t of toast.list(); track t.id) {
        <div class="toast" [class.toast--ok]="t.kind === 'ok'" [class.toast--bad]="t.kind === 'bad'" (click)="toast.dismiss(t.id)" title="dismiss">
          {{ t.text }}
        </div>
      }
    </div>
  `,
})
export class ToastHost {
  constructor(protected toast: ToastService) {}
}
