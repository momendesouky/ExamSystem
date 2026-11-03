# ExamSystem API — Endpoint Reference

Base URL (dev): `http://localhost:5030/api`

**Auth legend**

| Mark | Meaning |
|---|---|
| 🔓 | Anonymous — no token needed |
| 🔑 | Any authenticated user (Student *or* Instructor) |
| 🟢 | Students only — `[Authorize(Roles = "Student")]` |
| 📚 | Instructors only — `[Authorize(Roles = "Instructor")]` |

Tokens: login/register return an **access JWT** (30 min, `Jwt:DurationInMinutes`) and a
**refresh token** (7 days, `Jwt:RefreshDurationInDays`). The client sends
`Authorization: Bearer <access token>`; when it expires the UI auto-calls `/auth/refresh`
(retry-once) and on failure signs out.

---

## 1. AuthController — accounts & sessions

| Endpoint | Auth | Request body | What it does | Errors |
|---|---|---|---|---|
| `POST /auth/register` | 🔓 | `{ "displayName", "email", "password" }` | Creates an account (UserName = email), assigns the **Student** role (instructors are seeded, never self-registered). Returns full session: user info + access token + refresh token. | 400 — email already registered / weak password rules |
| `POST /auth/login` | 🔓 | `{ "email", "password" }` | Validates credentials, returns user info, roles, and a **token pair** (access + refresh). | 404 / 400 — *"Wrong email or password."* |
| `POST /auth/refresh` | 🔓 | `{ "token": "<refreshToken>" }` | Looks up the token's **SHA-256 hash** — must exist, be unrevoked, unexpired. Issues a **new access + refresh pair and rotates**: old row marked `RevokedOn` + linked via `ReplacedByToken`. | 400 — invalid / *"Revoked refresh token."* / *"Expired refresh token — please sign in again."* |
| `POST /auth/logout` | 🔓 | `{ "token": "<refreshToken>" }` | Server-side sign-out: marks the token row `RevokedOn` so nothing new can ever be minted from it. Always **`204 No Content`** (unknown / already-revoked token = harmless no-op). Works even when the access token is already expired — it does not require any JWT. | — (never errors) |

---

## 2. SubjectsController — subject catalog

| Endpoint | Auth | Request body | What it does | Errors |
|---|---|---|---|---|
| `GET /subjects` | 🔑 | — | Lists all subjects (`id`, `name`) — the 4 seeded: Math, Physics, Programming, General Knowledge. Used for login chips, the student practice picker, and the instructor's subject selector when composing exams. No CRUD — subjects exist only via seeding. | — |

---

## 3. QuestionsController — question bank (whole controller 📚)

| Endpoint | Auth | Request body | What it does | Errors |
|---|---|---|---|---|
| `GET /questions` | 📚 | — | The bank **scoped to this instructor's subjects** (via `InstructorSubjects`). Includes choices **with `isCorrect`** — the answer key, only exposed to the owner. | — |
| `POST /questions` | 📚 | `{ "text", "type": "MCQ"\|"TrueFalse"\|"Essay", "points", "subjectId", "choices": [{ "text", "isCorrect" }] }` | Adds a reusable bank question (`IsBank = true`). Validates: instructor teaches the subject, correct choice count per type, exactly one correct choice. | 400 — not your subject / invalid choices / **essays not accepted via bank** (they're created inside exam composition) |

---

## 4. ExamsController

| Endpoint | Auth | Request body | What it does | Errors |
|---|---|---|---|---|
| `GET /exams/my` | 📚 | — | All exams **created by this instructor** (matching `Exam.InstructorId`), drafts included, with `questionsCount`. | — |
| `POST /exams` | 📚 | `{ "title", "subjectId", "durationMinutes", "passingScore?", "questionIds": [..], "essays": [{ "text", "points" }] }` | Composes an exam: bank questions must exist, belong to the same subject, and can't be essays (*"essays … the instructor writes them himself"* → inline). Each `essays[]` entry becomes a new `IsBank = false` Question. Saved **unpublished**, `MaxAttempts` from settings (3). | 400 — doesn't teach subject / missing bank question / wrong-subject question / essay chosen from bank; requires ≥1 question in total |
| `PATCH /exams/{id}/publish` | 📚 | — (`{}`) | Publish/unpublish own exam. Only the creator can publish (400 otherwise); needs ≥1 question. | 404 unknown exam; 400 not yours / no questions |
| `GET /exams/available` | 🔑 | — | Published exams relevant to the caller: for students — published + attempt budget not exhausted; for instructors — their own published exams. Includes `questionsCount`. | — |

---

## 5. AttemptsController — the exam hall (whole controller 🟢)

| Endpoint | Auth | Request body | What it does | Errors |
|---|---|---|---|---|
| `POST /attempts/start/{examId}` | 🟢 | — (`{}`) | Starts an attempt: exam must be published, attempts used ≤ `MaxAttempts`. Creates the `Attempt` (status `InProgress`), one `AttemptAnswer` row per question, fixes the `QuestionOrder`, returns the paper: title, duration, `remainingMinutes`, and **sanitized questions** (choices carry no `isCorrect`). | 400 — not published / attempts exhausted; 404 unknown exam |
| `POST /attempts/generate/{subjectId}` | 🟢 | — (`{}`), query `?count=10` | Builds a **practice paper**: picks `count` random bank questions of the subject, creates an `IsGenerated`, unpublished exam, and starts an attempt on it immediately. | 400 — not enough bank questions |
| `GET /attempts/{attemptId}` | 🟢 | — | Resumes an InProgress attempt (ownership check) after a refresh/reconnect: same sanitized paper + live `remainingMinutes`. | 400 — not yours / already submitted; 404 unknown |
| `POST /attempts/{attemptId}/submit` | 🟢 | `{ "answers": [{ "questionId", "choiceId?", "essayText?" }] }` | Final sweep of an attempt: MCQ/TrueFalse — exact `choiceId` matching the flagged correct choice scores full `Points` (0 otherwise); essays store `essayText` and stay unscored. Sets `AutoScore`, `SubmittedAt`, status → **`Submitted`**. Returns `SubmitResultDto` (autoScore, totalObjectivePoints, essay points pending review). | 400 — not yours / not InProgress / time rules; 404 unknown |
| `GET /attempts/mine` | 🟢 | — | The student's transcript: every attempt across exams (#, scores, status, pass verdicts). | — |

---

## 6. ReviewController — instructor grading (whole controller 📚)

| Endpoint | Auth | Request body | What it does | Errors |
|---|---|---|---|---|
| `GET /review/exams/{examId}/attempts` | 📚 | — | The grading queue for **an exam you own** — only `Status == Submitted` attempts (just finished, essays pending). | 400 — *"You can only review attempts of your own exams."*; 404 unknown exam |
| `GET /review/attempts/{attemptId}` | 📚 | — | Full answer sheet of an owned attempt, ordered by the exam's fixed question order: question text, choices + `isCorrect`, student's picked choice + correctness, `essayText` / `essayScore`. | 400 — attempt's exam isn't yours |
| `POST /review/attempts/{attemptId}/grade` | 📚 | `[ { "answerId", "score" } ]` | Grades one or more **essay** answers: refuses non-submitted attempts, non-essay answers (*"scored automatically"*), and scores outside `0..points`. Writes `EssayScore`. | 400 — *"Send at least one essay grade."* / unknown answer / not essay / out of range; ownership checks |
| `POST /review/attempts/{attemptId}/finalize` | 📚 | — (`{}`) | Closes the attempt: **every essay must already be graded** → `FinalScore = AutoScore + Σ EssayScore`, `Passed = FinalScore >= PassingScore`, status → **`Graded`** (permanent). | 400 — *"N essay answer(s) are not graded yet."* / already finalized; ownership checks |

---

## Cross-cutting security rules

- **Role gates at controller level** — `AttemptsController` is all-Student, `ReviewController` / `QuestionsController` all-Instructor.
- **Ownership re-checked inside services** — even with a valid token, an attempt/exam belonging to someone else responds `400` ("not yours") rather than leaking data.
- **Answer keys never travel to students** — student-facing DTOs strip `isCorrect` and any correct-choice flag.
- **Refresh tokens are stored only as SHA-256 hashes**; the raw token lives only in the browser's local storage. Rotation invalidates used tokens; logout revokes them.

## Auth flow recap (implemented)

```
login/register ──▶ access (30 min) + refresh (7 d)  ──▶ localStorage
   │
   ├── API call 401 (expired) ──▶ /auth/refresh ──▶ new pair (old rotated away) ──▶ retry once
   │                                     └─ fail ──▶ logout + redirect to /login
   └── Sign out button ──▶ /auth/logout (revokes refresh row) ──▶ clear local session
```
