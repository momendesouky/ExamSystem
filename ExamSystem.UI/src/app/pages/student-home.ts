import { Component, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { Api, Exam, Subject, Taking } from '../shared/api';
import { ToastService } from '../shared/toast';

interface StartState { busy: boolean; examId?: number; }

@Component({
  selector: 'app-student-home',
  imports: [FormsModule, DatePipe],
  template: `
    <div class="page-head">
      <div>
        <span class="kicker">Office of the registrar</span>
        <h1 class="page-title">Examination <em>board</em></h1>
        <p class="page-sub">Papers currently open for candidates. Seeds of every pin are the date of posting.</p>
      </div>
      <span class="spacer"></span>
      <div class="stamp stamp--review stamp--in">{{ today | date:'d MMM y' }}</div>
    </div>

    <div class="cards">
      @for (e of exams(); track e.id) {
        <article class="sheet exam-card">
          <span class="clip"></span>
          <div class="stamp card-stamp {{ e.instructorName === 'System Generated' ? 'stamp--review' : 'stamp--blue' }}" style="transform:rotate(4deg)">
            {{ e.subjectName }}
          </div>
          <h2 class="sheet-title" style="max-width:78%">{{ e.title }}</h2>

          <dl class="exam-meta">
            <dt>Proctor</dt><dd>{{ e.instructorName }}</dd>
            <dt>Duration</dt><dd class="mono">{{ e.durationMinutes }} min</dd>
            <dt>To pass ≥</dt><dd class="mono">{{ e.passingScore }} pts</dd>
            <dt>Questions</dt><dd class="mono">{{ e.questionsCount }} · max {{ e.maxAttempts }} attempts</dd>
          </dl>

          <div class="exam-actions">
            <button class="btn btn--chalk" [disabled]="busy(e.id)" (click)="enter(e)">
              @if (busy(e.id)) { <span class="spin"></span> Seating… } @else { Take a seat → }
            </button>
          </div>
        </article>
      } @empty {
        <div class="blank" style="grid-column:1/-1">No papers posted yet — enjoy the quiet hallway. ☕</div>
      }
    </div>

    <section class="sheet" style="margin-top:34px">
      <div class="sheet-head">
        <span class="sheet-title">Compose-on-demand practice</span>
        <span class="stamp stamp--draft" style="transform:rotate(3deg)">Auto · no proctor</span>
      </div>
      <p style="color:var(--ink-soft); font-size:13.5px; max-width:70ch; margin:0 0 14px">
        Pick a subject and the hall hands you a private paper pulled at random from that subject's bank —
        objective questions only, graded <b>the moment you submit</b>. Stays off your public board.
      </p>
      <div class="row row--wrap" style="gap:18px; align-items:flex-end">
        <div style="flex:2; min-width:250px">
          <span class="kicker" style="margin-bottom:8px; display:block">Subject</span>
          <div class="chips">
            @for (s of subjects(); track s.id) {
              <button class="chip" [class.chip--on]="s.id === practiceSubject()" (click)="practiceSubject.set(s.id)">{{ s.name }}</button>
            }
          </div>
        </div>
        <label class="field" style="width:110px; margin:0">
          <span>Questions</span>
          <select class="input mono" [(ngModel)]="count">
            @for (n of [5, 8, 10, 13, 15]; track n) { <option [ngValue]="n">{{ n }}</option> }
          </select>
        </label>
        <button class="btn btn--amber" [disabled]="generating() || !practiceSubject()" (click)="practice()">
          @if (generating()) { <span class="spin"></span> <span class="spin-label">Composing…</span> } @else { Compose paper ✎ }
        </button>
      </div>
    </section>
  `,
  styles: [`
    .stamp-label { letter-spacing: .1em; }
    .spin-label { margin-left: 4px; }
  `],
})
export class StudentHome {
  private api = inject(Api);
  private router = inject(Router);
  private toast = inject(ToastService);

  protected today = new Date();
  protected exams = signal<Exam[]>([]);
  protected subjects = signal<Subject[]>([]);
  protected practiceSubject = signal<number | 0>(0);
  protected generating = signal(false);
  protected count = 10;
  protected starts = signal<StartState>({ busy: false });

  ngOnInit() {
    this.api.available().subscribe(e => this.exams.set(e));
    this.api.subjects().subscribe(s => this.subjects.set(s));
  }

  protected busy(id: number) { return this.starts().busy && this.starts().examId === id; }

  protected enter(e: Exam) {
    this.starts.set({ busy: true, examId: e.id });
    this.api.startAttempt(e.id).subscribe({
      next: (t: Taking) => this.router.navigate(['/take', t.attemptId]),
      error: () => this.starts.set({ busy: false }),
    });
  }

  protected practice() {
    if (!this.practiceSubject()) return;
    this.generating.set(true);
    this.api.generatePractice(this.practiceSubject(), this.count).subscribe({
      next: t => this.router.navigate(['/take', t.attemptId]),
      error: () => this.generating.set(false),
    });
  }
}
