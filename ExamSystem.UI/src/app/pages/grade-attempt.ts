import { Component, OnInit, inject, signal } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { Api, ReviewAnswer, ReviewAttempt } from '../shared/api';
import { ToastService } from '../shared/toast';

@Component({
  selector: 'app-grade-attempt',
  imports: [DecimalPipe, FormsModule, RouterLink],
  template: `
    @if (report(); as r) {
      <div class="page-head">
        <div>
          <span class="kicker">Report · {{ r.examTitle }}</span>
          <h1 class="page-title" style="font-size:clamp(26px,3.6vw,40px)">{{ r.studentName }} <em>· attempt N°{{ r.attemptNumber }}</em></h1>
          <p class="page-sub">
            Candidates objective work was marked instantly.
            @if (r.status === 'Graded') { This attempt is already sealed below. } @else { The red pen awaits the essay pages. }
          </p>
        </div>
        <span class="spacer"></span>
        @if (r.status === 'Graded') {
          @if (r.passed) { <span class="stamp stamp--big stamp--pass stamp--in">Officially passed</span> }
          @else { <span class="stamp stamp--big stamp--fail stamp--in">Not passed</span> }
        } @else {
          <span class="stamp stamp--big stamp--review stamp--in">Needs marking</span>
        }
      </div>

      <div class="take-grid">
        <div>
          @for (ans of r.answers ?? []; track ans.answerId; let i = $index) {
            <article class="sheet" style="margin-top:16px">
              <div class="sheet-head" style="padding-bottom:9px; margin-bottom:8px">
                <span class="qnum">Q{{ i + 1 }}</span>
                <span class="tag tag--{{ ans.type === 'MCQ' ? 'mcq' : ans.type === 'TrueFalse' ? 'tf' : 'essay' }}">
                  {{ ans.type === 'MCQ' ? 'Multiple choice' : ans.type === 'TrueFalse' ? 'True / False' : 'Essay' }}
                </span>
                <span class="spacer"></span>
                <span class="mono" style="font-size:12px; color:var(--ink-soft)">{{ ans.points | number:'1.0-2' }} pts</span>
                @if (ans.type !== 'Essay') {
                  @if (ans.isCorrect) { <span class="seal-tick" style="border-color:var(--chalk); color:var(--chalk); background:var(--chalk-soft)">✓</span> }
                  @else { <span class="seal-tick" style="border-color:var(--pen); color:var(--pen); background:var(--pen-soft)">✕</span> }
                } @else {
                  <span class="mono recorded">
                    @if (ans.essayScore !== null && ans.essayScore !== undefined) { graded {{ ans.essayScore | number:'1.0-2' }} } @else { unmarked }
                  </span>
                }
              </div>

              <p class="q-text">{{ ans.questionText }}</p>

              @if (ans.type !== 'Essay') {
                <ul class="soln soln--mark">
                  @for (c of ans.choices; track c.id) {
                    <li [class.soln--correct]="c.isCorrect" [class.soln--picked]="ans.studentChoiceText === c.text">
                      <span class="mk">
                        @if (ans.studentChoiceText === c.text) {
                          @if (c.isCorrect) { ✓ picked } @else { ✕ picked }
                        }
                        @else if (c.isCorrect) { correct }
                      </span>
                      {{ c.text }}
                    </li>
                  }
                </ul>
                <p class="pennote" style="margin:10px 0 0">
                  @if (ans.isCorrect) { chose correctly — {{ ans.points }} pts to the instant score. }
                  @else if (!ans.studentChoiceText) { left blank — zero for this one. }
                  @else { wrong pick — instant score untouched. }
                </p>
              } @else {
                <div class="essaypaper">
                  <p class="essaytext">{{ ans.essayText || '— candidate left the page blank —' }}</p>
                </div>
                @if (r.status !== 'Graded') {
                  <div class="graderow">
                    <span class="pennlabel">Award</span>
                    <input class="penmark" type="number" [min]="0" [max]="ans.points" step="0.5"
                      [ngModel]="scoreVal(ans)" (ngModelChange)="onScore(ans, $event)" [name]="'e' + ans.answerId"
                      [class.penmark--bad]="bad(ans)" />
                    <span class="mono" style="color:var(--ink-soft); font-size:12px">/ {{ ans.points | number:'1.0-2' }} pts</span>
                  </div>
                }
              }
            </article>
          }
        </div>

        <aside class="take-side">
          <div class="sheet" style="padding:18px 20px">
            <span class="kicker">Marking summary</span>
            <div class="press" style="display:grid; gap:7px 10px; font-size:12.5px; color:var(--ink-soft); margin-top:10px">
              <span>Instant objective</span><b class="mono">{{ r.autoScore | number:'1.2-2' }}</b>
              <span>Essay points on offer</span><b class="mono">{{ essayPoints() | number:'1.0-2' }}</b>
              <span>Red-inked so far</span><b class="mono">{{ inkScore() | number:'1.0-2' }}</b>
              <span style="border-top:1.5px dotted var(--line); padding-top:7px">Projected final</span>
              <b class="mono" style="border-top:1.5px dotted var(--line); padding-top:7px; font-size:17px">{{ r.autoScore + inkScore() | number:'1.2-2' }}</b>
            </div>

            @if (r.status === 'Submitted') {
              <hr class="dots-rule" />
              <button class="btn btn--pen btn--wide" [disabled]="busy()" (click)="fileMarks()">
                @if (busy()) { <span class="spin"></span> Inking… } @else { File the red marks ✒ }
              </button>
              <button class="btn btn--chalk btn--wide" style="margin-top:10px" [disabled]="busy() || unmarkedCount() > 0" (click)="makeOfficial()" [title]="unmarkedCount() > 0 ? 'Grade every essay first' : 'Make the mark official'">
                @if (busy()) { <span class="spin"></span> } @else { Make it official — finalize ⚑ }
              </button>
              @if (unmarkedCount() > 0) {
                <p class="pennote" style="margin-top:10px">{{ unmarkedCount() }} essay(s) still unmarked — the seal waits for the pen.</p>
              }
            } @else {
              <div class="scorebox" style="border:1.5px solid var(--line); border-radius:3px; padding:14px 16px; display:grid; gap:4px; margin-top:12px">
                <span class="kicker">Sealed final</span>
                <b class="mono" style="font-size:32px; line-height:1; letter-spacing:-1px">{{ r.finalScore | number:'1.2-2' }}</b>
                <span class="mono" style="color:var(--ink-soft)">= {{ r.autoScore | number:'1.2-2' }} auto + {{ essayInk() | number:'1.2-2' }} pen</span>
              </div>
            }
            <a class="btn btn--ghost btn--wide" style="margin-top:10px" [routerLink]="['/review', r.examId]">← Marking queue</a>
          </div>
        </aside>
      </div>
    } @else {
      <div class="page"><div class="blank">Unrolling the paper… <span class="spin spin--ink"></span></div></div>
    }
  `,
  styles: [`
    .q-text { font-family:var(--font-display); font-size:18px; font-weight:600; margin:12px 0 10px; line-height:1.35; }
    .seal-tick { width:22px; height:22px; border-radius:50%; border:1.5px solid; display:grid; place-items:center; font-size:11px; font-weight:700; }
    .recorded { font-size:11px; letter-spacing:.08em; color:var(--chalk); }
    .soln--mark { list-style:none; padding:0; margin:0; display:grid; gap:7px; font-size:14px; color:var(--ink-soft); }
    .soln--mark li { display:flex; gap:10px; align-items:center; padding:7px 10px; border-radius:3px; border:1.5px dotted var(--line); }
    .soln--correct { color:var(--chalk); border-color: var(--chalk) !important; background: var(--chalk-soft); }
    .soln--picked:not(.soln--correct) { color:var(--pen); border-color: var(--pen) !important; background: var(--pen-soft); }
    .mk { font-family:var(--font-mono); font-size:9.5px; letter-spacing:.14em; text-transform:uppercase; color:inherit; opacity:.8; min-width:64px; }
    .essaypaper { border:1.5px solid var(--line); border-radius:3px; padding:6px 14px;
      background-image: repeating-linear-gradient(var(--sheet), var(--sheet) 27px, var(--line) 28px); }
    .essaytext { line-height:28px; font-size:14.5px; margin:0; color: var(--ink); }
    .graderow { display:flex; align-items:center; gap:12px; margin-top:14px; }
    .penglabel, .pennlabel { font-family:var(--font-pen); color:var(--pen); font-size:19px; }
    .penmark { width:86px; font-family:var(--font-pen); font-size:26px; color:var(--pen); text-align:center;
      border:none; border-bottom:2px solid var(--pen); background:transparent; outline:none; }
    .penmark:focus { border-bottom-style:dashed; }
    .penmark--bad { color: var(--ink-faint); border-bottom-color: var(--line); }
  `],
})
export class GradeAttempt implements OnInit {
  private api = inject(Api);
  private route = inject(ActivatedRoute);
  private toast = inject(ToastService);

  protected report = signal<ReviewAttempt | null>(null);
  protected scores = signal<Record<number, number>>({});
  protected busy = signal(false);

  private attemptId = 0;

  ngOnInit() {
    this.attemptId = Number(this.route.snapshot.paramMap.get('attemptId'));
    this.api.reviewAttempt(this.attemptId).subscribe(r => {
      this.report.set(r);
      const s: Record<number, number> = {};
      (r.answers ?? []).filter(a => a.type === 'Essay').forEach(a => {
        if (a.essayScore !== null && a.essayScore !== undefined) s[a.answerId] = a.essayScore;
      });
      this.scores.set(s);
    });
  }

  protected scoreVal(a: ReviewAnswer): number | null {
    const v = this.scores()[a.answerId];
    return v === undefined ? null : v;
  }
  protected onScore(a: ReviewAnswer, value: number) {
    this.scores.update(s => ({ ...s, [a.answerId]: value }));
  }
  protected bad(a: ReviewAnswer): boolean { return this.scoreVal(a) === null; }
  protected unmarkedCount(): number {
    return (this.report()?.answers ?? []).filter(a => a.type === 'Essay' && this.bad(a)).length;
  }
  protected essayPoints(): number {
    return (this.report()?.answers ?? []).filter(a => a.type === 'Essay').reduce((acc, a) => acc + a.points, 0);
  }
  protected inkScore(): number {
    return (this.report()?.answers ?? [])
      .filter(a => a.type === 'Essay' && !this.bad(a))
      .reduce((acc, a) => acc + (this.scores()[a.answerId] ?? 0), 0);
  }
  protected essayInk(): number {
    const r = this.report();
    if (!r?.answers) return 0;
    return r.answers.filter(a => a.type === 'Essay' && a.essayScore !== null && a.essayScore !== undefined)
      .reduce((acc, a) => acc + (a.essayScore ?? 0), 0);
  }

  protected fileMarks() {
    const r = this.report();
    if (!r) return;
    const essays = (r.answers ?? []).filter(a => a.type === 'Essay');
    const incomplete = essays.filter(a => this.bad(a));
    if (incomplete.length) { this.toast.error(`${incomplete.length} essay(s) still lack a mark.`); return; }
    const over = essays.filter(a => (this.scores()[a.answerId] ?? 0) > a.points || ((this.scores()[a.answerId] ?? 0) as number) < 0);
    if (over.length) { this.toast.error('Marks must be between 0 and the question\'s value.'); return; }

    this.busy.set(true);
    this.api.gradeEssays(this.attemptId, essays.map(a => ({ answerId: a.answerId, score: this.scores()[a.answerId] })))
      .subscribe({
        next: () => {
          this.busy.set(false);
          this.toast.ok('Red marks filed. Seal it when you are satisfied.');
          this.refresh();
        },
        error: () => this.busy.set(false),
      });
  }

  protected makeOfficial() {
    if (this.busy()) return;
    this.busy.set(true);
    this.api.finalize(this.attemptId).subscribe({
      next: a => {
        this.busy.set(false);
        this.toast.ok(`Official: final score ${a.finalScore ?? 0} — ${a.passed ? 'passed' : 'not passed'}.`);
        this.refresh();
      },
      error: () => this.busy.set(false),
    });
  }

  private refresh() {
    this.api.reviewAttempt(this.attemptId).subscribe(r => {
      this.report.set(r);
      const s: Record<number, number> = {};
      (r.answers ?? []).filter(a => a.type === 'Essay').forEach(a => {
        if (a.essayScore !== null && a.essayScore !== undefined) s[a.answerId] = a.essayScore;
      });
      this.scores.set(s);
    });
  }
}
