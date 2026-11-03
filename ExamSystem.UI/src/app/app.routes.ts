import { Routes } from '@angular/router';
import { Shell } from './shell';
import { authGuard, guestGuard, homeRedirect, instructorGuard, studentGuard } from './shared/guards';
import { Login } from './pages/login';
import { Register } from './pages/register';
import { StudentHome } from './pages/student-home';
import { TakeExam } from './pages/take-exam';
import { Attempts } from './pages/attempts';
import { InstructorHome } from './pages/instructor-home';
import { CreateExam } from './pages/create-exam';
import { Bank } from './pages/bank';
import { ReviewList } from './pages/review-list';
import { GradeAttempt } from './pages/grade-attempt';

export const routes: Routes = [
  { path: 'login', component: Login, canActivate: [guestGuard] },
  { path: 'register', component: Register, canActivate: [guestGuard] },
  {
    path: '',
    component: Shell,
    canActivate: [authGuard],
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'board' },
      { path: 'board', component: StudentHome, canActivate: [studentGuard] },
      { path: 'take/:attemptId', component: TakeExam, canActivate: [studentGuard] },
      { path: 'attempts', component: Attempts, canActivate: [studentGuard] },
      { path: 'teach', component: InstructorHome, canActivate: [instructorGuard] },
      { path: 'teach/create', component: CreateExam, canActivate: [instructorGuard] },
      { path: 'teach/bank', component: Bank, canActivate: [instructorGuard] },
      { path: 'review/:examId', component: ReviewList, canActivate: [instructorGuard] },
      { path: 'grade/:attemptId', component: GradeAttempt, canActivate: [instructorGuard] },
    ],
  },
  { path: '**', redirectTo: '' },
];
