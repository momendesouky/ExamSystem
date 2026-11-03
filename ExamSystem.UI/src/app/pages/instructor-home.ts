import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Api, Exam } from '../shared/api';
import { ToastService } from '../shared/toast';

@Component({
  selector: 'app-instructor-home',
  imports: [RouterLink],
  template: `
    <div class="page-head">
      <div>
        <span class="kicker">Faculty · inkwell board</span>
        <h1 class="page-title">Faculty <em>desk</em></h1>
        <p class="page-sub">Your papers — drafts wait privately until the seal goes on.</p>
      </div>
      <span class="spacer"></span>
      <div class="row row--wrap">
        <a class="btn btn--ghost" routerLink="/teach/bank">Question bank</a>
        <a class="btn btn--chalk" routerLink="/teach/create">Compose new paper ✎</a>
      </div>
    </div>

    <div class="cards">
      @for (e of exams(); track e.id) {
        <article class="sheet exam-card">
          <span class="clip"></span>
          <div class="card-stamp">
            @if (e.isPublished) { <span class="stamp stamp--pass" style="display:inline-block; transform:rotate(5deg)">Published</span> }
            @else { <span class="stamp stamp--draft" style="display:inline-block; transform:rotate(5deg)">Draft</span> }
          </div>
          <h2 class="sheet-title" style="max-width:76%">{{ e.title }}</h2>
          <span class="tag tag--chalk" style="align-self:flex-start">{{ e.subjectName }}</span>

          <dl class="exam-meta">
            <dt>Set for</dt><dd>pass ≥ {{ e.passingScore }} pts</dd>
            <dt>Length</dt><dd class="mono">{{ e.durationMinutes }} min · {{ e.questionsCount }} questions</dd>
            <dt>Candidates</dt><dd class="mono">up to {{ e.maxAttempts }} attempts each</dd>
          </dl>

          <div class="exam-actions">
            <a class="btn" [routerLink]="['/review', e.id]">Red pen review →</a>
            @if (!e.isPublished) {
              <button class="btn btn--ghost" [disabled]="sealing() === e.id" (click)="seal(e)" title="Put it on the student board">
                @if (sealing() === e.id) { <span class="spin spin--ink"></span> } @else { Seal &amp; publish }
              </button>
            }
          </div>
        </article>
      } @empty {
        <div class="blank" style="grid-column:1/-1">Nothing on the desk yet — compose your first paper. ✎</div>
      }
    </div>
  `,
})
export class InstructorHome {
  private api = inject(Api);
  private toast = inject(ToastService);

  protected exams = signal<Exam[]>([]);
  protected sealing = signal<number | null>(null);

  ngOnInit() { this.reload(); }
  private reload() { this.api.myExams().subscribe(e => this.exams.set(e)); }

  protected seal(e: Exam) {
    this.sealing.set(e.id);
    this.api.publish(e.id).subscribe(() => {
      this.sealing.set(null);
      this.toast.ok(`“${e.title}” is now on the candidates' board.`);
      this.reload();
    }, () => this.sealing.set(null));
  }
}
