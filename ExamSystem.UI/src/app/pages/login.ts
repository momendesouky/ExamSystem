import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { Api } from '../shared/api';
import { Auth } from '../shared/auth';
import { ToastService } from '../shared/toast';

@Component({
  selector: 'app-login',
  imports: [FormsModule, RouterLink],
  template: `
    <div class="margin-rule"></div>
    <div class="gate">
      <div class="gate__brand">
        <div class="seal">I</div>
        <h1 class="seal-title">Examinations, sealed &amp; delivered<span class="accent">.</span></h1>
        <p class="seal-sub">Timed papers, scantron marks, stamped verdicts — a small departmental
          exam hall for Math, Physics, Programming &amp; General Knowledge.</p>
        <div class="chips gate__chips">
          <span class="tag tag--chalk">Mathematics</span>
          <span class="tag tag--chalk">Physics</span>
          <span class="tag tag--chalk">Programming</span>
          <span class="tag tag--chalk">General Knowledge</span>
        </div>
        <dl class="demo">
          <dt>Candidate key</dt><dd>student1&#64;exam.com · Stud&#64;1234</dd>
          <dt>Proctor key</dt><dd><span class="kicker" style="display:none"></span>instructor1&#64;exam.com · Inst&#64;1234</dd>
        </dl>
      </div>

      <form class="sheet gate__form" (ngSubmit)="go()" #f="ngForm">
        <div class="sheet-head">
          <span class="sheet-title">Admission ticket</span>
          <span class="stamp stamp--blue">01 · Entry</span>
        </div>

        <label class="field">
          <span>Email address</span>
          <input class="input" type="email" name="email" [(ngModel)]="email" required autocomplete="email" placeholder="you&#64;exam.com" />
        </label>
        <label class="field">
          <span>Password</span>
          <input class="input" type="password" name="password" [(ngModel)]="password" required autocomplete="current-password" placeholder="••••••••" />
        </label>

        @if (err()) { <p class="pennote" style="margin:2px 0 10px">{{ err() }}</p> }

        <button class="btn btn--chalk btn--wide" type="submit" [disabled]="busy()">
          @if (busy()) { <span class="spin"></span> } @else { Take my seat → }
        </button>

        <hr class="dots-rule" />
        <p class="gate__alt">No account? <a routerLink="/register" class="reg-link">register as a candidate</a></p>
      </form>
    </div>
  `,
  styles: [`
    .gate { position: relative; z-index: 1; min-height: 100vh; max-width: 1060px; margin: 0 auto;
      padding: 44px 22px 60px; display: grid; grid-template-columns: 1.05fr 420px; gap: 44px; align-items: center; }
    .gate__brand { padding-left: 10px; }
    .seal { width: 64px; height: 64px; border-radius: 50%; border: 2px solid var(--ink);
      box-shadow: inset 0 0 0 4px var(--paper), inset 0 0 0 6px var(--ink), 4px 4px 0 rgba(37,42,49,.14);
      display: grid; place-items: center; font-family: var(--font-display); font-weight: 900; font-size: 30px; margin-bottom: 22px; }
    .seal-title { font-size: clamp(34px, 4.6vw, 54px); font-weight: 900; letter-spacing: -1px; margin-bottom: 14px; }
    .accent { color: var(--chalk); }
    .seal-sub { color: var(--ink-soft); max-width: 46ch; margin: 0 0 20px; }
    .gate__chips { margin-bottom: 30px; }
    .demo { font-size: 12.5px; color: var(--ink-soft); border-top: 1.5px dotted var(--line); padding-top: 16px; max-width: 420px; }
    .demo dt { font-family: var(--font-mono); font-size: 9.5px; font-weight: 700; letter-spacing: .2em; text-transform: uppercase; color: var(--ink-faint); }
    .demo dd { margin: 2px 0 12px; font-family: var(--font-mono); font-size: 12px; }
    .gate__form { align-self: center; }
    .gate__alt { margin: 0; font-size: 13px; color: var(--ink-soft); text-align: center; }
    .reg-link { color: var(--chalk); font-weight: 600; text-decoration-color: var(--amber); text-underline-offset: 3px; }
    @media (max-width: 880px) {
      .gate { grid-template-columns: 1fr; gap: 28px; padding-top: 24px; }
      .demo { display: none; }
    }
  `],
})
export class Login {
  private api = inject(Api);
  private auth = inject(Auth);
  private router = inject(Router);
  private toast = inject(ToastService);

  protected email = '';
  protected password = '';
  protected busy = signal(false);
  protected err = signal<string | null>(null);

  go() {
    if (!this.email || !this.password) { this.err.set('Both fields are required to enter the hall.'); return; }
    this.busy.set(true); this.err.set(null);
    this.api.login(this.email, this.password).subscribe({
      next: user => {
        this.auth.set(user);
        this.toast.ok(`Signed in as ${user.displayName}`);
        this.router.navigate(user.roles[0] === 'Instructor' ? ['/teach'] : ['/board']);
      },
      error: () => { this.busy.set(false); this.err.set('Wrong email or password — check your keys.'); },
    });
  }
}
