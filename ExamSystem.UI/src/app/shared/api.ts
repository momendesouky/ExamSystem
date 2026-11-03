
import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';

export const API_BASE = 'http://localhost:5030/api';


export interface UserDto { id: string; displayName: string; email: string; roles: string[]; token: string; refreshToken: string; refreshTokenExpiresOn: string; }
export interface Subject { id: number; name: string; }
export interface Exam { id: number; title: string; subjectName: string; instructorName: string; durationMinutes: number; passingScore: number; maxAttempts: number; isPublished: boolean; questionsCount: number; }
export interface QuestionChoice { id: number; text: string; isCorrect: boolean; }
export interface Question { id: number; text: string; type: 'MCQ' | 'TrueFalse' | 'Essay'; points: number; subjectId: number; subjectName: string; choices: QuestionChoice[]; }
export interface StudentChoice { id: number; text: string; }
export interface StudentQuestion { id: number; text: string; type: 'MCQ' | 'TrueFalse' | 'Essay'; points: number; choices: StudentChoice[]; }
export interface Taking { attemptId: number; attemptNumber: number; examId: number; title: string; durationMinutes: number; remainingMinutes: number; questions: StudentQuestion[]; }
export interface SubmitResult { attemptId: number; attemptNumber: number; status: string; autoScore: number; totalObjectivePoints: number; submittedAt: string; message: string; finalScore?: number; passed?: boolean; }
export interface Attempt { id: number; examId: number; examTitle: string; attemptNumber: number; startedAt: string; submittedAt?: string; status: string; autoScore: number; finalScore?: number; passed?: boolean; }
export interface ReviewAnswer { answerId: number; questionId: number; questionText: string; type: 'MCQ' | 'TrueFalse' | 'Essay'; points: number; choices: QuestionChoice[]; studentChoiceText?: string; isCorrect?: boolean; essayText?: string; essayScore?: number; }
export interface ReviewAttempt { attemptId: number; examId: number; examTitle: string; studentName: string; attemptNumber: number; status: string; autoScore: number; finalScore?: number; passed?: boolean; answers?: ReviewAnswer[]; }
export interface EssayDraft { text: string; points: number; }

@Injectable({ providedIn: 'root' })
export class Api {
  private http = inject(HttpClient);
  private get<T>(url: string) { return this.http.get<T>(`${API_BASE}${url}`); }
  private post<T>(url: string, body: unknown) { return this.http.post<T>(`${API_BASE}${url}`, body); }

  login(email: string, password: string) { return this.post<UserDto>('/auth/login', { email, password }); }
  register(displayName: string, email: string, password: string) { return this.post<UserDto>('/auth/register', { displayName, email, password }); }
  refresh(refreshToken: string) { return this.post<UserDto>('/auth/refresh', { token: refreshToken }); }
  logout(refreshToken: string) { return this.post<void>('/auth/logout', { token: refreshToken }); }

  subjects() { return this.get<Subject[]>('/subjects'); }

  bank() { return this.get<Question[]>('/questions'); }
  addQuestion(dto: { text: string; type: string; points: number; subjectId: number; choices: { text: string; isCorrect: boolean }[] }) { return this.post<Question>('/questions', dto); }

  myExams() { return this.get<Exam[]>('/exams/my'); }
  createExam(dto: { title: string; subjectId: number; durationMinutes: number; passingScore?: number; questionIds: number[]; essays: EssayDraft[] }) { return this.post<Exam>('/exams', dto); }
  publish(id: number) { return this.http.patch<Exam>(`${API_BASE}/exams/${id}/publish`, {}); }
  available() { return this.get<Exam[]>('/exams/available'); }

  startAttempt(examId: number) { return this.post<Taking>(`/attempts/start/${examId}`, {}); }
  generatePractice(subjectId: number, count: number) { return this.post<Taking>(`/attempts/generate/${subjectId}?count=${count}`, {}); }
  resumeAttempt(attemptId: number) { return this.get<Taking>(`/attempts/${attemptId}`); }
  submit(attemptId: number, answers: { questionId: number; choiceId?: number | null; essayText?: string | null }[]) { return this.post<SubmitResult>(`/attempts/${attemptId}/submit`, { answers }); }
  myAttempts() { return this.get<Attempt[]>('/attempts/mine'); }

  reviewAttempts(examId: number) { return this.get<ReviewAttempt[]>(`/review/exams/${examId}/attempts`); }
  reviewAttempt(attemptId: number) { return this.get<ReviewAttempt>(`/review/attempts/${attemptId}`); }
  gradeEssays(attemptId: number, grades: { answerId: number; score: number }[]) { return this.post('/review/attempts/' + attemptId + '/grade', grades); }
  finalize(attemptId: number) { return this.post<Attempt>(`/review/attempts/${attemptId}/finalize`, {}); }
}
