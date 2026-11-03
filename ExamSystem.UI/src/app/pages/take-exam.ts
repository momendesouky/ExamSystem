import { Component, OnDestroy, OnInit, computed, inject, signal } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Api, StudentQuestion, SubmitResult, Taking } from '../shared/api';
import { ToastService } from '../shared/toast';

@Component({
  selector: 'app-take-exam',
  imports: [DecimalPipe, RouterLink],
  template: `
    @if (taking(); as t) {
      @if (!result()) {
        <div class="take-grid page" style="padding-top:12px">
          <div>
            <div class="take-head">
              <div>
                <span class="kicker">Paper N°{{ t.attemptNumber }} · attempt {{ t.attemptNumber }}</span>
                <h1 class="page-title" style="font-size:clamp(24px,3.4vw,38px)">{{ t.title }}</h1>
                <p class="page-sub">{{ t.questions.length }} questions · {{ totalPoints() }} points on offer · answers kept in ink</p>
              </div>
            </div>

            @if (timeUp()) {
              <div class="sheet" style="border-color:var(--pen); background:#fdf1ee">
                <b style="font-family:var(--font-display)">Time has passed.</b>
                <span class="pennote" style="margin-left:8px">The pen is lifted — hand in what you have.</span>
              </div>
            }

            @for (q of t.questions; track q.id; let i = $index) {
              <article class="sheet" style="margin-top:16px" [class.sheet--blank]="showBlanks() && isBlank(q)">
                <div class="sheet-head" style="padding-bottom:9px; margin-bottom:6px">
                  <span class="qnum">Q{{ i + 1 }}</span>
                  <span class="tag tag--{{ typeTag(q.type) }}">{{ typeName(q.type) }}</span>
                  <span class="spacer"></span>
                  <span class="mono" style="font-size:12px; color:var(--ink-soft)">{{ q.points | number:'1.0-2' }} pts</span>
                  @if (!isBlank(q)) { <span class="seal-tick" title="answered">✓</span> }
                </div>

                <p class="q-text">{{ q.text }}</p>

                @switch (q.type) {
                  @case ('Essay') {
                    <textarea class="input ruled"
                      [class.input--bad]="showBlanks() && isBlank(q)"
                      [value]="essays()[q.id] || ''"
                      (input)="onEssay(q, $any($event.target).value)"
                      placeholder="Write your answer on the lines…"></textarea>
                  }
                  @case ('TrueFalse') {
                    <div class="tf-row">
                      <button type="button" class="tf-chip" [class.tf-chip--picked]="marks()[q.id] === trueChoice(q).id" (click)="pick(q, trueChoice(q).id)">TRUE</button>
                      <button type="button" class="tf-chip" [class.tf-chip--picked]="marks()[q.id] === falseChoice(q).id" (click)="pick(q, falseChoice(q).id)">FALSE</button>
                    </div>
                  }
                  @default {
                    <div>
                      @for (c of q.choices; track c.id; let j = $index) {
                        <label class="opt" [class.opt--picked]="marks()[q.id] === c.id">
                          <input type="radio" [name]="'q' + q.id" [checked]="marks()[q.id] === c.id" (change)="pick(q, c.id)" />
                          <span class="opt__bubble">{{ letters[j] }}</span>
                          <span class="opt__text">{{ c.text }}</span>
                        </label>
                      }
                    </div>
                  }
                }
              </article>
            }
            <div style="height:90px"></div>
          </div>

          <aside class="take-side">
            <div class="ticket" [class.ticket--warn]="seconds() <= 300">
              <div>
                <div class="ticket__num">{{ clock() }}</div>
                <div class="ticket__label">remaining</div>
              </div>
              <span class="spacer"></span>
              <div class="ticket__label">ink sealing<br/>auto flag<br/>at 00:00</div>
            </div>

            <div class="sheet" style="padding:16px 18px">
              <span class="kicker">Progress</span>
              <div class="row" style="margin:9px 0 10px; justify-content:space-between">
                <b class="mono" style="font-size:15px">{{ answered() }} / {{ t.questions.length }}</b>
                <span style="font-size:11px; color:var(--ink-soft)" class="mono">answered</span>
              </div>
              <div class="dots">
                @for (q of t.questions; track q.id; let i = $index) {
                  <i [class]="dotClass(q)"></i>
                }
              </div>
              <hr class="dots-rule" />
              <button class="btn btn--wide" [disabled]="busy()" (click)="confirmSubmit()">
                @if (busy()) { <span class="spin"></span> Sealing… } @else { Sign &amp; hand in ✉ }
              </button>
              <button class="btn btn--ghost btn--wide" style="margin-top:9px" routerLink="/board">Preserve &amp; leave</button>
              <p style="font-size:11.5px; color:var(--ink-soft); margin:12px 0 0; line-height:1.5">
                Leaving keeps the attempt open. Questions stay in <i>your</i> shuffled order.
              </p>
            </div>

            <div class="sheet" style="padding:16px 18px">
              <span class="kicker">On the record</span>
              <ul class="fineprint">
                <li>Auto-marked instantly (objective part)</li>
                <li>Essays go under the proctor's red pen</li>
                <li>Every attempt is filed permanently</li>
              </ul>
            </div>
          </aside>

          @if (modal()) {
            <div class="modal-veil" (click)="modal.set(false)">
              <div class="sheet" (click)="$event.stopPropagation()">
                <div class="sheet-head"><span class="sheet-title">Hand in the paper?</span><span class="stamp stamp--blue">Final</span></div>
                @let blanks = t.questions.length - answered();
                @if (blanks > 0) {
                  <p style="margin:0 0 14px; color:var(--ink-soft)">
                    <b style="color:var(--pen)">{{ blanks }} question(s) still blank</b> — you can still sign, blanks simply score zero.
                  </p>
                } @else {
                  <p style="margin:0 0 14px; color:var(--ink-soft)">Every question carries ink. Signing sends it for instant marking.</p>
                }
                <div class="row row--wrap" style="justify-content:flex-end">
                  <button class="btn btn--ghost" (click)="modal.set(false)">Keep writing</button>
                  <button class="btn btn--chalk" (click)="submit()">Sign it ✉</button>
                </div>
              </div>
            </div>
          }
        </div>
      } @else if (result(); as r) {
        <div class="page" style="padding-top:26px; max-width:820px">
          <div class="sheet sent-sheet">
            <div class="seal-mark">
              @if (r.status === 'Graded') {
                <span class="stamp stamp--big stamp--in {{ r.passed ? 'stamp--pass' : 'stamp--fail' }}">{{ r.passed ? 'Officially passed' : 'Not passed' }}</span>
              } @else {
                <span class="stamp stamp--big stamp--review stamp--in">Under review</span>
              }
            </div>
            <h1 class="page-title" style="font-size:34px; margin-top:6px">Filed as <em>{{ r.status === 'Graded' ? 'graded' : 'submitted' }}</em>, attempt N°{{ r.attemptNumber }}</h1>
            <p style="color:var(--ink-soft); margin:8px 0 18px">{{ r.message }}</p>

            <div class="grid-2">
              <div class="scorebox">
                <span class="kicker">Instant objective</span>
                <b class="mono scorebig">{{ r.autoScore | number:'1.2-2' }}</b>
                <span class="mono" style="color:var(--ink-soft)">/ {{ r.totalObjectivePoints | number:'1.2-2' }} pts</span>
              </div>
              @if (r.status === 'Graded') {
                <div class="scorebox">
                  <span class="kicker">Final score</span>
                  <b class="mono scorebig">{{ r.finalScore | number:'1.2-2' }}</b>
                  <span class="mono" style="color:var(--ink-soft)">/ sealed by exam rules</span>
                </div>
              } @else {
                <div class="scorebox">
                  <span class="kicker">Essay part</span>
                  <span class="serif" style="font-size:19px; font-style:italic">awaits the red pen…</span>
                  <span class="mono" style="color:var(--ink-soft); font-size:11px">final score lands after grading</span>
                </div>
              }
            </div>

            <hr class="dots-rule" />
            <div class="row row--wrap" style="justify-content:flex-end">
              <a class="btn btn--ghost" routerLink="/attempts">My transcript</a>
              <a class="btn btn--chalk" routerLink="/board">Back to the board</a>
            </div>
          </div>
        </div>
      }
    } @else {
      <div class="page"><div class="blank">Fetching your paper… <span class="spin spin--ink"></span></div></div>
    }
  `,
  styles: [`
    .take-head { display:flex; align-items:flex-end; gap:18px; margin-bottom:18px; }
    .q-text { font-family:var(--font-display); font-size:18.5px; font-weight:600; margin:12px 0 12px; line-height:1.35; }
    .sheet--blank { border-color: var(--pen); box-shadow: 4px 5px 0 rgba(179,64,46,.18); }
    .seal-tick { width:22px; height:22px; border-radius:50%; border:1.5px solid var(--chalk); color:var(--chalk);
      display:grid; place-items:center; font-size:12px; font-weight:700; background:var(--chalk-soft); }
    .fineprint { margin:10px 0 0; padding-left:16px; font-size:11.5px; color:var(--ink-soft); line-height:1.7; }
    .scorebox { border:1.5px solid var(--line); border-radius:3px; padding:14px 16px; display:grid; gap:4px; }
    .scorebig { font-size:34px; line-height:1; letter-spacing:-1px; }
    .sent-sheet { text-align:left; position:relative; padding-top:34px; }
    .seal-mark { position:absolute; top:-24px; right:24px; }
    .dots i { display:block; }
  `],
})
export class TakeExam implements OnInit, OnDestroy {
  private api = inject(Api);
  private route = inject(ActivatedRoute);
  private toast = inject(ToastService);
  private timer: any;

  protected letters = 'ABCDEFGH'.split('');
  protected taking = signal<Taking | null>(null);
  protected marks = signal<Record<number, number>>({});      
  protected essays = signal<Record<number, string>>({});     
  protected result = signal<SubmitResult | null>(null);
  protected seconds = signal(0);
  protected busy = signal(false);
  protected modal = signal(false);
  protected showBlanks = signal(false);
  protected timeUp = signal(false);

  private attemptId = 0;
  private done = false;

  ngOnInit() {
    const id = Number(this.route.snapshot.paramMap.get('attemptId'));
    this.attemptId = id;
    this.api.resumeAttempt(id).subscribe((t: Taking) => {
      this.taking.set(t);
      this.seconds.set(t.remainingMinutes * 60);
      this.timer = setInterval(() => this.tick(), 1000);
    });
  }
  ngOnDestroy() { if (this.timer) clearInterval(this.timer); }

  private tick() {
    if ((this.seconds() ?? 0) > 0) this.seconds.update(s => s - 1);
    else if (!this.done) {
      this.timeUp.set(true);
      this.toast.error('Time is over. Hand the paper in to have it marked.');
    }
  }

  protected clock(): string {
    const s = this.seconds();
    const m = Math.floor(s / 60), r = s % 60;
    return `${String(m).padStart(2, '0')}:${String(r).padStart(2, '0')}`;
  }

  protected totalPoints(): string {
    return (this.taking()?.questions ?? []).reduce((a, q) => a + q.points, 0).toFixed(2);
  }
  protected typeName(t: string) { return t === 'MCQ' ? 'Multiple choice' : t === 'TrueFalse' ? 'True / False' : 'Essay'; }
  protected typeTag(t: string) { return t === 'MCQ' ? 'mcq' : t === 'TrueFalse' ? 'tf' : 'essay'; }
  protected trueChoice(q: StudentQuestion) { return q.choices.find(c => c.text === 'True') ?? q.choices[0]; }
  protected falseChoice(q: StudentQuestion) { return q.choices.find(c => c.text === 'False') ?? q.choices[1]; }

  protected pick(q: StudentQuestion, choiceId: number) {
    if (this.timeUp()) return;
    this.marks.update(m => ({ ...m, [q.id]: choiceId }));
  }
  protected onEssay(q: StudentQuestion, text: string) {
    if (this.timeUp()) return;
    this.essays.update(m => ({ ...m, [q.id]: text }));
  }

  private answerText(q: StudentQuestion): number | string | null {
    return q.type === 'Essay' ? this.essays()[q.id] : this.marks()[q.id];
  }
  protected isBlank(q: StudentQuestion): boolean {
    const v = this.answerText(q);
    return v === undefined || v === null || (typeof v === 'string' ? v.trim() === '' : false);
  }
  protected answered(): number {
    return (this.taking()?.questions ?? []).filter(q => !this.isBlank(q)).length;
  }
  protected dotClass(q: StudentQuestion): string {
    return `dots${q.type === 'Essay' ? ' essay' : ''}${this.isBlank(q) ? '' : ' on'}`;
  }

  protected confirmSubmit() {
    const blanks = (this.taking()?.questions ?? []).filter(q => this.isBlank(q)).length;
    if (blanks > 0) { this.showBlanks.set(true); this.toast.error(`${blanks} question(s) still blank — ink them or accept zero.`); }
    this.modal.set(true);
  }

  protected submit() {
    const t = this.taking();
    if (!t || this.done) return;
    const payloads = t.questions
      .filter(q => !this.isBlank(q))
      .map(q => {
        const v = this.answerText(q)!;
        return q.type === 'Essay'
          ? { questionId: q.id, choiceId: null, essayText: String(v).trim() }
          : { questionId: q.id, choiceId: v as number, essayText: null };
      });
    this.busy.set(true);
    this.api.submit(this.attemptId, payloads).subscribe({
      next: r => { this.done = true; this.modal.set(false); clearInterval(this.timer); this.result.set(r); window.scrollTo({ top: 0 }); },
      error: () => this.busy.set(false),
    });
  }
}
