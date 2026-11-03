import { Injectable, signal } from '@angular/core';

export interface Toast { id: number; kind: 'ok' | 'bad' | 'info'; text: string; }

@Injectable({ providedIn: 'root' })
export class ToastService {
  readonly list = signal<Toast[]>([]);
  private seq = 0;

  ok(text: string) { this.push('ok', text); }
  error(text: string) { this.push('bad', text); }
  info(text: string) { this.push('info', text); }

  private push(kind: Toast['kind'], text: string) {
    const id = ++this.seq;
    this.list.update(l => [...l.slice(-3), { id, kind, text }]);
    setTimeout(() => this.list.update(l => l.filter(t => t.id !== id)), 4600);
  }
  dismiss(id: number) { this.list.update(l => l.filter(t => t.id !== id)); }
}
