import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { Api, Exam, Question, Subject } from '../shared/api';
import { ToastService } from '../shared/toast';

@Component({
  selector: 'app-create-exam',
  imports: [FormsModule, RouterLink, DecimalPipe],
  template: `
    <div class="page-head">
      <div>
        <span class="kicker">Faculty · composition room</span>
        <h1 class="page-title">Compose a <em>paper</em></h1>
        <p class="page-sub">Objective items come from the bank; essays you write here and now, in your own words.</p>
      </div>
    </div>

    <div class="take-grid">
      <div>
        <section class="sheet">
          <div class="sheet-head"><span class="sheet-title">1 · Requisites</span><span class="tag tag--chalk">Required</span></div>
          <div class="grid-2">
            <label class="field"><span>Subject</span>
              <select class="input mono" [(ngModel)]="subjectId" (ngModelChange)="onSubject()">
                <option [ngValue]="0" disabled>— choose a subject —</option>
                @for (s of subjects(); track s.id) { <option [ngValue]="s.id">{{ s.name }}</option> }
              </select>
            </label>
            <label class="field"><span>Title</span>
              <input class="input" [(ngModel)]="title" placeholder="e.g. Signals &amp; Systems — Quiz I" />
            </label>
          </div>
          <div class="grid-2">
            <label class="field"><span>Duration (minutes)</span>
              <input class="input mono" type="number" [(ngModel)]="duration" min="5" />
            </label>
            <label class="field"><span>Passing score — optional (default 60)</span>
              <input class="input mono" type="number" [(ngModel)]="passing" min="0" placeholder="60" />
            </label>
          </div>
        </section>

        <section class="sheet">
          <div class="sheet-head"><span class="sheet-title">2 · From the bank</span><span class="tag tag--mcq">MCQ + True/False only</span></div>
          @if (bank().length === 0 && subjectId > 0) {
            <div class="blank">No objective questions filed under this subject yet.</div>
          } @else if (subjectId === 0) {
            <div class="blank">Pick a subject to browse its bank.</div>
          } @else {
            <div class="bank-list">
              @for (q of bank(); track q.id) {
                <label class="bankrow" [class.bankrow--on]="picked().includes(q.id)">
                  <input type="checkbox" [checked]="picked().includes(q.id)" (change)="toggle(q.id)" />
                  <span class="checkmark"></span>
                  <span class="bankrow__text">{{ q.text }}</span>
                  <span class="spacer"></span>
                  <span class="tag tag--{{ q.type === 'MCQ' ? 'mcq' : 'tf' }}">{{ q.type === 'MCQ' ? 'MCQ' : 'T / F' }}</span>
                  <span class="mono" style="font-size:11px; color:var(--ink-soft); width:52px; text-align:right">{{ q.points | number:'1.0-2' }} pts</span>
                </label>
              }
            </div>
          }
        </section>

        <section class="sheet">
          <div class="sheet-head"><span class="sheet-title">3 · Your own essays</span><span class="tag tag--essay">Written by hand</span></div>
          @for (e of essays(); let i = $index; track e) {
            <div class="essaydraft">
              <div class="row" style="margin-bottom:8px">
                <span class="qnum">Essay {{ i + 1 }}</span>
                <span class="spacer"></span>
                <button class="btn btn--ghost btn--sm" (click)="removeEssay(i)">Remove ✕</button>
              </div>
              <textarea class="input ruled" [value]="e.text" (input)="essays()[i].text = $any($event.target).value" placeholder="Pose a question worth thinking about…"></textarea>
              <label class="field" style="margin:10px 0 0; max-width:130px"><span>Points</span>
                <input class="input mono" type="number" [value]="e.points" min="1" (input)="essays()[i].points = +$any($event.target).value" />
              </label>
            </div>
          } @empty {
            <div class="blank">No essays on this paper yet.</div>
          }
          <button class="btn btn--ghost btn--wide" style="margin-top:14px" (click)="addEssay()">+ Add an essay question</button>
        </section>
      </div>

      <aside class="take-side">
        <div class="sheet" style="padding:18px 20px">
          <span class="kicker">Press summary</span>
          <div class="press">
            <span>Objective items</span><b class="mono">{{ picked().length }}</b>
            <span>Essay questions</span><b class="mono">{{ essays().length }}</b>
            <span>Total value</span><b class="mono">{{ totalPoints() }} pts</b>
          </div>
          <hr class="dots-rule" />
          <button class="btn btn--chalk btn--wide" [disabled]="busy() || !ready()" (click)="create()">
            @if (busy()) { <span class="spin"></span> Pressing… } @else { Create sealed draft → }
          </button>
          <a class="btn btn--ghost btn--wide" style="margin-top:9px" routerLink="/teach">Back to desk</a>
          @if (!ready()) { <p style="font-size:11.5px; color:var(--ink-soft); margin:10px 0 0">Needs: subject · title · at least one question (bank or essay).</p> }
        </div>
      </aside>
    </div>
  `,
  styles: [`
    .bank-list { display:grid; gap:8px; max-height:420px; overflow:auto; padding:2px; }
    .bankrow { display:flex; align-items:center; gap:12px; padding:10px 12px; border:1.5px solid var(--line);
      border-radius:3px; cursor:pointer; transition: all .12s; background:var(--sheet); }
    .bankrow:hover { border-color: var(--ink-soft); background: var(--amber-soft); }
    .bankrow--on { border-color: var(--chalk); background: var(--chalk-soft); }
    .bankrow input { display:none; }
    .checkmark { width:19px; height:19px; border:2px solid var(--ink); border-radius:3px; display:grid; place-items:center;
      font-size:11px; font-weight:700; color:transparent; transition:all .12s; flex:0 0 auto; }
    .bankrow--on .checkmark { background:var(--chalk); color:#f6f1e5; border-color:var(--chalk); }
    .bankrow--on .checkmark::after { content:'✓'; }
    .bankrow__text { font-size:13.5px; line-height:1.4; }
    .essaydraft { border:1.5px dashed var(--line); border-radius:3px; padding:12px; margin-bottom:12px; }
    .press { display:grid; grid-template-columns:1fr auto; gap:7px 10px; font-size:12.5px; color:var(--ink-soft); margin-top:10px; }
    .press b { font-size:14px; text-align:right; }
  `],
})
export class CreateExam implements OnInit {
  private api = inject(Api);
  private toast = inject(ToastService);
  private router = inject(Router);

  protected subjects = signal<Subject[]>([]);
  protected bank = signal<Question[]>([]);
  protected picked = signal<number[]>([]);
  protected essays = signal<{ text: string; points: number }[]>([]);
  protected busy = signal(false);

  protected subjectId = 0;
  protected title = '';
  protected duration = 40;
  protected passing: number | null = null;

  ngOnInit() { this.api.subjects().subscribe(s => this.subjects.set(s)); }

  protected onSubject() {
    this.picked.set([]);
    this.bank.set([]);
    if (!this.subjectId) return;
    
    this.api.bank().subscribe(all => this.bank.set(all.filter(q => q.subjectId === this.subjectId)));
  }

  protected toggle(id: number) {
    this.picked.update(p => p.includes(id) ? p.filter(x => x !== id) : [...p, id]);
  }

  protected addEssay() { this.essays.update(e => [...e, { text: '', points: 5 }]); }
  protected removeEssay(i: number) { this.essays.update(e => e.filter((_, j) => j !== i)); }

  protected totalPoints(): string {
    const bankPts = this.bank().filter(q => this.picked().includes(q.id)).reduce((a, q) => a + q.points, 0);
    const essayPts = this.essays().reduce((a, e) => a + (e.points || 0), 0);
    return (bankPts + essayPts).toFixed(2);
  }

  protected ready(): boolean {
    return this.subjectId > 0 && this.title.trim().length >= 3 && (this.picked().length > 0 || this.essays().length > 0);
  }

  protected create() {
    const essays = this.essays().filter(e => e.text.trim() && e.points > 0);
    if (essays.length < this.essays().length) {
      this.toast.error('Every essay needs text and a positive points value.');
      return;
    }
    this.busy.set(true);
    this.api.createExam({
      title: this.title.trim(),
      subjectId: this.subjectId,
      durationMinutes: this.duration || 40,
      passingScore: this.passing === null || (this.passing as unknown as number) <= 0 ? undefined : this.passing,
      questionIds: this.picked(),
      essays,
    }).subscribe({
      next: (exam: Exam) => {
        this.busy.set(false);
        this.toast.ok(`Draft sealed — “${exam.title}” with ${exam.questionsCount} questions.`);
        this.router.navigate(['/teach']);
      },
      error: () => this.busy.set(false),
    });
  }
}
