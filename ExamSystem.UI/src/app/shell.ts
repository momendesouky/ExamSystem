import { Component, computed, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { Auth } from './shared/auth';
import { ToastHost } from './shared/toast-host';
import { ToastService } from './shared/toast';

@Component({
  selector: 'app-shell',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, ToastHost],
  template: `
    <div class="margin-rule"></div>
    <header class="topbar">
      <div class="topbar__in">
        <a class="brand" routerLink="">
          <span class="brand__seal">I</span>
          <span class="brand__word">
            <b>Inkwell</b>
            <span>Examination · Board</span>
          </span>
        </a>
        <nav class="nav">
          @if (isStudent()) {
            <a routerLink="/board" routerLinkActive="active"><sup>01</sup>Board</a>
            <a routerLink="/attempts" routerLinkActive="active"><sup>02</sup>Transcript</a>
          }
          @if (isInstructor()) {
            <a routerLink="/teach" routerLinkActive="active"><sup>01</sup>Faculty desk</a>
            <a routerLink="/teach/create" routerLinkActive="active"><sup>02</sup>Compose exam</a>
            <a routerLink="/teach/bank" routerLinkActive="active"><sup>03</sup>Question bank</a>
          }
        </nav>
        <span class="spacer"></span>
        <div class="who">
          <span class="who__init">{{ auth.initials() }}</span>
          <span class="who__name">
            <b>{{ auth.user()?.displayName }}</b>
            <span>{{ auth.role() }}</span>
          </span>
          <button class="btn btn--ghost btn--sm" (click)="out()">Sign out</button>
        </div>
      </div>
    </header>
    <router-outlet />
  `,
})
export class Shell {
  private authSrv = inject(Auth);
  private router = inject(Router);
  private toast = inject(ToastService);
  protected auth = this.authSrv;
  protected isStudent = computed(() => this.authSrv.role() === 'Student');
  protected isInstructor = computed(() => this.authSrv.role() === 'Instructor');
  async out() {
    this.toast.ok('Signed out.');
    await this.authSrv.serverLogout(); // revoke refresh token server-side + clear local session
    this.router.navigate(['/login']);
  }
}
