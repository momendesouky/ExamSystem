import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { Api, ReviewAttempt } from '../shared/api';

@Component({
  selector: 'app-review-list',
  imports: [DatePipe, DecimalPipe, RouterLink],
  template: `
    <div class="page-head">
      <div>
        <span class="kicker">Red pen · marking queue</span>
        <h1 class="page-title">Awaiting the <em>pen</em></h1>
        <p class="page-sub">Submitted papers awaiting the red pen; graded ones sit ready below.</p>
      </div>
      <span class="spacer"></span>
      <a class="btn btn--ghost" routerLink="/teach">← Desk</a>
    </div>

    <div class="sheet">
      @if (rows().length) {
        <table class="ledger">
          <thead>
            <tr>
              <th>Candidate</th>
              <th style="width:90px">Attempt</th>
              <th style="width:150px">Submitted</th>
              <th style="width:110px">Auto score</th>
              <th style="width:170px">Status</th>
              <th style="width:180px"></th>
            </tr>
          </thead>
          <tbody>
            @for (a of rows(); track a.attemptId) {
              <tr>
                <td><b class="serif" style="font-weight:600; font-size:15px">{{ a.studentName }}</b></td>
                <td class="num">N°{{ a.attemptNumber }}</td>
                <td class="mono" style="font-size:12px">{{ a.status === 'InProgress' ? '—' : (a.status === 'Submitted' ? 'just now' : 'graded') }}</td>
                <td class="num score-now">{{ a.autoScore | number:'1.2-2' }}</td>
                <td>
                  @switch (a.status) {
                    @case ('InProgress') { <span class="stamp stamp--draft">still writing</span> }
                    @case ('Submitted') { <span class="stamp stamp--review">needs marking</span> }
                    @case ('Graded') {
                      @if (a.passed) { <span class="stamp stamp--pass">passed</span> }
                      @else { <span class="stamp stamp--fail">not passed</span> }
                    }
                    @default { <span class="stamp stamp--draft">{{ a.status }}</span> }
                  }
                </td>
                <td style="text-align:right">
                  <a class="btn btn--sm {{ a.status === 'Submitted' ? '' : 'btn--ghost' }}" [routerLink]="['/grade', a.attemptId]">
                    {{ a.status === 'Submitted' ? 'Open for marking ✎' : 'View report' }}
                  </a>
                </td>
              </tr>
            }
          </tbody>
        </table>
      } @else {
        <div class="blank">No submissions on this paper yet.</div>
      }
    </div>
  `,
})
export class ReviewList implements OnInit {
  private api = inject(Api);
  private route = inject(ActivatedRoute);
  protected rows = signal<ReviewAttempt[]>([]);
  ngOnInit() {
    const id = Number(this.route.snapshot.paramMap.get('examId'));
    this.api.reviewAttempts(id).subscribe(r => this.rows.set(r));
  }
}
