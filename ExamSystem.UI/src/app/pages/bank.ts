import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api, Question, Subject } from '../shared/api';
import { ToastService } from '../shared/toast';

@Component({
  selector: 'app-bank',
  imports: [FormsModule],
  template: `
    <div class="page-head">
      <div>
        <span class="kicker">Faculty · the vault</span>
        <h1 class="page-title">Question <em>bank</em></h1>
        <p class="page-sub">Objective stock only — essays are composed at the press, not hoarded here.</p>
      </div>
      <span class="spacer"></span>
      <button class="btn btn--chalk" (click)="composerOpen.set(!composerOpen())">{{ composerOpen() ? 'Fold composer ▲' : 'File new item ＋' }}</button>
    </div>

    @if (composerOpen()) {
      <section class="sheet" style="margin-bottom:26px">
        <div class="sheet-head"><span class="sheet-title">Composer</span><span class="stamp stamp--blue">11 · File</span></div>
        <div class="grid-2">
          <label class="field"><span>Subject</span>
            <select class="input mono" [(ngModel)]="cSubject" name="cSubject">
              @for (s of subjects(); track s.id) { <option [ngValue]="s.id">{{ s.name }}</option> }
            </select>
          </label>
          <label class="field"><span>Type</span>
            <select class="input mono" [(ngModel)]="cType" name="cType" (ngModelChange)="onComposerType()">
              <option value="MCQ">Multiple choice</option>
              <option value="TrueFalse">True / False</option>
            </select>
          </label>
        </div>
        <label class="field"><span>Question text</span>
          <textarea class="input ruled" [(ngModel)]="cText" name="cText" placeholder="State the question exactly as candidates will read it…"></textarea>
        </label>
        <div class="grid-2" style="align-items:end">
          <label class="field" style="margin:0"><span>Points</span>
            <input class="input mono" type="number" [(ngModel)]="cPoints" min="1" name="cPoints" />
          </label>
        </div>

        @if (cType === 'MCQ') {
          <hr class="dots-rule" />
          <span class="kicker">Choices — tick the correct one</span>
          <div style="display:grid; gap:0; margin-top:8px">
            @for (ch of cChoices(); let i = $index; track i) {
              <div class="cch">
                <button type="button" class="cbubble {{ letters[i] }}" [class.cbubble--on]="ch.correct" (click)="cChoices.update(a => a.map((x, j) => ({ ...x, correct: j === i })))" [title]="'Mark ' + letters[i] + ' as the answer'">{{ letters[i] }}</button>
                <input class="input" [value]="ch.text" (input)="cChoices.update(a => a.map((x, j) => j === i ? { ...x, text: $any($event.target).value } : x))" placeholder="choice {{ letters[i] }}" />
                @if (cChoices().length > 2) {
                  <button class="btn btn--ghost btn--sm" (click)="cChoices.update(a => a.filter((_, j) => j !== i))">✕</button>
                }
              </div>
            }
          </div>
          @if (cChoices().length < 6) {
            <button class="btn btn--ghost btn--sm" style="margin-top:10px" (click)="cChoices.update(a => [...a, { text: '', correct: false }])">+ choice</button>
          }
        } @else {
          <hr class="dots-rule" />
          <span class="kicker">The correct answer</span>
          <div class="tf-row" style="margin-top:10px; max-width:340px">
            <button type="button" class="tf-chip" [class.tf-chip--picked]="cAnswer()" (click)="cAnswer.set(true)">TRUE</button>
            <button type="button" class="tf-chip" [class.tf-chip--picked]="!cAnswer()" (click)="cAnswer.set(false)">FALSE</button>
          </div>
        }

        <hr class="dots-rule" />
        <div class="row" style="justify-content:flex-end">
          <button class="btn btn--chalk" [disabled]="busy()" (click)="file()">
            @if (busy()) { <span class="spin"></span> Filing… } @else { File to bank → }
          </button>
        </div>
      </section>
    }

    <div class="chips" style="margin-bottom:20px">
      <button class="chip" [class.chip--on]="filter() === 0" (click)="filter.set(0)">All my subjects</button>
      @for (s of subjects(); track s.id) {
        <button class="chip" [class.chip--on]="filter() === s.id" (click)="filter.set(s.id)">{{ s.name }}</button>
      }
    </div>

    <div class="cards">
      @for (q of visible(); track q.id) {
        <article class="sheet exam-card">
          <div class="card-stamp" style="top:10px; right:14px; transform:rotate(5deg)">
            <span class="tag tag--{{ q.type === 'MCQ' ? 'mcq' : 'tf' }}">{{ q.type === 'MCQ' ? 'MCQ' : 'T / F' }}</span>
          </div>
          <span class="mono" style="font-size:10px; letter-spacing:.14em; color:var(--ink-faint)">#{{ q.id }} · {{ q.subjectName.toUpperCase() }}</span>
          <p class="serif" style="font-weight:600; font-size:16.5px; margin:6px 0 4px; max-width:88%">{{ q.text }}</p>
          <hr class="dots-rule" />
          <ul class="soln">
            @for (c of q.choices; track c.id) {
              <li [class.soln--correct]="c.isCorrect">
                @if (c.isCorrect) { <span class="seal" title="correct">✓</span> }
                {{ c.text }}
              </li>
            }
          </ul>
          <div class="exam-actions" style="margin-top:10px">
            <span class="mono" style="font-size:11.5px; color:var(--ink-soft)">worth {{ q.points }} pts</span>
          </div>
        </article>
      } @empty {
        <div class="blank" style="grid-column:1/-1">The vault drawer is empty for this view.</div>
      }
    </div>
  `,
  styles: [`
    .cch { display:grid; grid-template-columns: 34px 1fr 44px; gap:10px; align-items:center; margin-bottom:9px; }
    .cbubble { width:30px; height:30px; border:2px solid var(--ink); border-radius:50%; background:var(--sheet);
      cursor:pointer; font-family:var(--font-mono); font-weight:700; font-size:12px; transition:all .12s; }
    .cbubble:hover { border-color:var(--chalk); color:var(--chalk); }
    .cbubble--on { background:var(--chalk); color:#f6f1e5; border-color:var(--chalk); }
    .soln { list-style:none; padding:0; margin:0 0 2px; font-size:13.5px; color:var(--ink-soft);
      display:grid; gap:6px 0; grid-template-columns:1fr 1fr; }
    @media (max-width: 640px) { .soln { grid-template-columns: 1fr; } }
    .soln--correct { color:var(--chalk); font-weight:600; }
    .soln .seal { display:inline-grid; place-items:center; width:18px; height:18px; border:1.5px solid var(--chalk);
      border-radius:50%; font-size:10px; margin-right:7px; background:var(--chalk-soft); }
  `],
})
export class Bank implements OnInit {
  private api = inject(Api);
  private toast = inject(ToastService);

  protected letters = 'ABCDEF'.split('');
  protected subjects = signal<Subject[]>([]);
  protected all = signal<Question[]>([]);
  protected filter = signal(0);
  protected composerOpen = signal(false);
  protected busy = signal(false);

  
  protected cSubject = 0;
  protected cType: 'MCQ' | 'TrueFalse' = 'MCQ';
  protected cText = '';
  protected cPoints = 2;
  protected cChoices = signal([{ text: '', correct: true }, { text: '', correct: false }, { text: '', correct: false }, { text: '', correct: false }]);
  protected cAnswer = signal(true);

  protected visible = computed(() =>
    this.all().filter(q => this.filter() === 0 || q.subjectId === this.filter()));

  ngOnInit() {
    this.api.subjects().subscribe(s => { this.subjects.set(s); this.cSubject = s[0]?.id ?? 0; });
    this.reload();
  }
  private reload() { this.api.bank().subscribe(q => this.all.set(q)); }

  protected onComposerType() { this.cAnswer.set(true); }

  protected file() {
    if (this.cText.trim().length < 5) { this.toast.error('The question text is too thin to file.'); return; }
    if (!this.cSubject) { this.toast.error('Pick a subject for the drawer.'); return; }
    if (this.cPoints <= 0) { this.toast.error('Points must be positive.'); return; }

    const choices = this.cType === 'MCQ'
      ? this.cChoices().filter(c => c.text.trim()).map(c => ({ text: c.text.trim(), isCorrect: c.correct }))
      : [{ text: 'True', isCorrect: this.cAnswer() }, { text: 'False', isCorrect: !this.cAnswer() }];

    if (this.cType === 'MCQ') {
      if (choices.length < 2) { this.toast.error('An MCQ needs at least two filled choices.'); return; }
      if (choices.filter(c => c.isCorrect).length !== 1) { this.toast.error('Tick exactly one correct choice.'); return; }
    }

    this.busy.set(true);
    this.api.addQuestion({ text: this.cText.trim(), type: this.cType, points: this.cPoints, subjectId: this.cSubject, choices })
      .subscribe({
        next: q => {
          this.busy.set(false);
          this.all.update(list => [q, ...list]);
          this.toast.ok(`Filed to bank as #${q.id}.`);
          this.cText = '';
          this.cChoices.set([{ text: '', correct: true }, { text: '', correct: false }, { text: '', correct: false }, { text: '', correct: false }]);
        },
        error: () => this.busy.set(false),
      });
  }
}
