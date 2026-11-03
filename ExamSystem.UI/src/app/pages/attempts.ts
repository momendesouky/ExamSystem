import { Component, inject, signal } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { Api, Attempt } from '../shared/api';

@Component({
  selector: 'app-attempts',
  imports: [DatePipe, DecimalPipe, RouterLink],
  template: `
    <div class="page-head">
      <div>
        <span class="kicker">Permanent record</span>
        <h1 class="page-title">My <em>transcript</em></h1>
        <p class="page-sub">Every attempt is filed here forever — instant marks while you wait for the proctor.</p>
      </div>
      <span class="spacer"></span>
      <span class="stamp stamp--blue" style="transform:rotate(2deg)">Ledger · {{ attempts().length }} entries</span>
    </div>

    <div class="sheet">
      @if (attempts().length) {
        <table class="ledger">
          <thead>
            <tr>
              <th style="width:34px">N°</th>
              <th>Paper</th>
              <th style="width:120px">Filed</th>
              <th style="width:110px">Auto</th>
              <th style="width:130px">Verdict</th>
              <th style="width:110px"></th>
            </tr>
          </thead>
          <tbody>
            @for (a of attempts(); track a.id; let i = $index) {
              <tr>
                <td class="num">{{ a.attemptNumber }}</td>
                <td>
                  <b class="serif" style="font-weight:600; font-size:15px">{{ a.examTitle }}</b>
                  <div style="font-size:11px" class="mono">started {{ a.startedAt | date:'d MMM, HH:mm' }}</div>
                </td>
                <td style="font-size:12px" class="mono">{{ a.submittedAt ? (a.submittedAt | date:'d MMM, HH:mm') : '—' }}</td>
                <td class="num score-now">{{ a.autoScore | number:'1.2-2' }}</td>
                <td>
                  @switch (a.status) {
                    @case ('InProgress') { <span class="stamp stamp--review">writing…</span> }
                    @case ('Submitted')  { <span class="stamp stamp--review">under review</span> }
                    @case ('Graded') {
                      @if (a.passed) { <span class="stamp stamp--pass">passed</span> }
                      @else { <span class="stamp stamp--fail">not passed</span> }
                    }
                    @default { <span class="stamp stamp--draft">{{ a.status }}</span> }
                  }
                </td>
                <td style="text-align:right" class="num score-final">
                  @if (a.finalScore !== null && a.finalScore !== undefined) {
                    {{ a.finalScore | number:'1.2-2' }} pts
                  } @else { <span style="color:var(--ink-faint)">—</span> }
                </td>
              </tr>
            }
          </tbody>
        </table>
      } @else {
        <div class="blank">No entries in this ledger yet. <a routerLink="/board" style="color:var(--chalk); text-decoration:underline">Visit the board →</a></div>
      }
    </div>
  `,
})
export class Attempts {
  private api = inject(Api);
  protected attempts = signal<Attempt[]>([]);
  ngOnInit() { this.api.myAttempts().subscribe(a => this.attempts.set(a)); }
}
