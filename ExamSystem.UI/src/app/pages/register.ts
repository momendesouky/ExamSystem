import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { Api } from '../shared/api';
import { Auth } from '../shared/auth';
import { ToastService } from '../shared/toast';

@Component({
  selector: 'app-register',
  imports: [FormsModule, RouterLink],
  template: `
    <div class="margin-rule"></div>
    <div class="gate">
      <div class="gate__brand">
        <div class="seal">✎</div>
        <h1 class="seal-title">Enroll as a <em class="accent">candidate</em>.</h1>
        <p class="seal-sub">Self-registration issues a candidate registry entry and the Student role.
          Faculty accounts are appointment letters — assigned by the board, not by signup.</p>
        <p class="pennote" style="max-width:380px">Once in: take published exams (up to three attempts each),
          or ask the hall to compose practice papers from any subject's bank.</p>
      </div>

      <form class="sheet gate__form" (ngSubmit)="go()" #f="ngForm">
        <div class="sheet-head">
          <span class="sheet-title">Candidate registry</span>
          <span class="stamp stamp--review">02 · Enroll</span>
        </div>

        <label class="field"><span>Full name</span>
          <input class="input" name="name" [(ngModel)]="name" required placeholder="e.g. Sarah Henricks" />
        </label>
        <label class="field"><span>Email address</span>
          <input class="input" type="email" name="email" [(ngModel)]="email" required autocomplete="email" placeholder="you&#64;exam.com" />
        </label>
        <label class="field"><span>Password</span>
          <input class="input" type="password" name="password" [(ngModel)]="password" required minlength="6" autocomplete="new-password" placeholder="6+ characters" />
        </label>

        @if (err()) { <p class="pennote" style="margin:2px 0 10px">{{ err() }}</p> }

        <button class="btn btn--chalk btn--wide" [disabled]="busy()">
          @if (busy()) { <span class="spin"></span> } @else { File my enrollment → }
        </button>
        <hr class="dots-rule" />
        <p class="gate__alt">Already enrolled? <a routerLink="/login" class="reg-link">collect your ticket</a></p>
      </form>
    </div>
  `,
  styles: [`
    .gate { position: relative; z-index: 1; min-height: 100vh; max-width: 1060px; margin: 0 auto;
      padding: 44px 22px 60px; display: grid; grid-template-columns: 1.05fr 420px; gap: 44px; align-items: center; }
    .seal { width: 64px; height: 64px; border-radius: 50%; border: 2px solid var(--ink);
      box-shadow: inset 0 0 0 4px var(--paper), inset 0 0 0 6px var(--ink), 4px 4px 0 rgba(37,42,49,.14);
      display: grid; place-items: center; font-size: 28px; margin-bottom: 22px; }
    .seal-title { font-size: clamp(32px, 4.4vw, 50px); font-weight: 900; letter-spacing: -1px; margin-bottom: 14px; }
    .accent { color: var(--chalk); font-style: italic; }
    .seal-sub { color: var(--ink-soft); max-width: 46ch; margin: 0 0 12px; }
    .gate__alt { margin: 0; font-size: 13px; color: var(--ink-soft); text-align: center; }
    .reg-link { color: var(--chalk); font-weight: 600; text-decoration-color: var(--amber); text-underline-offset: 3px; }
    @media (max-width: 880px) { .gate { grid-template-columns: 1fr; gap: 28px; padding-top: 24px; } }
  `],
})
export class Register {
  private api = inject(Api);
  private auth = inject(Auth);
  private router = inject(Router);
  private toast = inject(ToastService);

  protected name = '';
  protected email = '';
  protected password = '';
  protected busy = signal(false);
  protected err = signal<string | null>(null);

  go() {
    if (this.name.trim().length < 2 || !this.email || this.password.length < 6) {
      this.err.set('Name, email and a 6+ character password, please.'); return;
    }
    this.busy.set(true); this.err.set(null);
    this.api.register(this.name.trim(), this.email, this.password).subscribe({
      next: user => {
        this.auth.set(user);
        this.toast.ok(`Welcome aboard, ${user.displayName}!`);
        this.router.navigate(['/board']);
      },
      error: () => { this.busy.set(false); this.err.set('The registry refused this form — maybe the email is already enrolled.'); },
    });
  }
}
