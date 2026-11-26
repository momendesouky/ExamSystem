# ExamSystem API — Endpoint Documentation

Base URL: `https://<host>/api` (all routes are prefixed with `/api`)

## Authentication (Cookies)

The API issues two **HTTP-only** cookies on successful login/register/refresh:

| Cookie | Purpose | Lifetime |
|--------|---------|----------|
| `access_token` | JWT access token sent on every authenticated request | 15 minutes (configurable via `Jwt:DurationInMinutes`) |
| `refresh_token` | Raw refresh token used to obtain a new access token | 7 days (configurable via `Jwt:RefreshDurationInDays`) |

Both cookies are `HttpOnly`, `Path=/`, and `Secure=true` in production. In development they are `Secure=false` with `SameSite=Lax`; in production `SameSite=None` (requires HTTPS).

The JWT Bearer middleware reads the access token from the `access_token` cookie. The `Authorization: Bearer <token>` header is still supported for existing clients.

> **Frontend:** send requests with credentials so the browser attaches the HTTP-only cookies:
> - `fetch(url, { credentials: 'include', ... })`
> - `axios.defaults.withCredentials = true`

---

## AuthController — `api/auth`

| Method | Endpoint | Auth | Body | Description |
|--------|----------|------|------|-------------|
| `POST` | `/auth/register` | Anonymous | `RegisterDto` | Register a new user (assigned role: Student). Issues access + refresh cookies. |
| `POST` | `/auth/login` | Anonymous | `LoginDto` | Authenticate by email + password. Issues access + refresh cookies. |
| `GET` | `/auth/users` | Authorized (any role) | — | List all users with ID, display name, email, roles. |
| `POST` | `/auth/refresh` | Anonymous | — | Reads `refresh_token` cookie, validates/rotates it, issues new access + refresh cookies. |
| `POST` | `/auth/logout` | Anonymous | — | Revokes the refresh token from the cookie and deletes both `access_token` and `refresh_token` cookies. Returns `204 No Content`. |

### DTOs
- `RegisterDto`: `{ email, password, displayName }`
- `LoginDto`: `{ email, password }`
- `UserDto` (response): `{ id, displayName, email, roles[], refreshTokenExpiresOn }` — **tokens are NOT returned in the body**; they live in cookies only.

---

## ExamsController — `api/exams`

| Method | Endpoint | Auth | Roles | Body | Description |
|--------|----------|------|-------|------|-------------|
| `GET` | `/exams/my` | Authorized | Instructor | — | Get exams owned by the current instructor. |
| `POST` | `/exams` | Authorized | Instructor | `CreateExamDto` | Create a new exam. |
| `PUT` | `/exams/{id:int}` | Authorized | Instructor, Admin | `CreateExamDto` | Update an exam (Admin can update any; instructor only their own). |
| `DELETE` | `/exams/{id:int}` | Authorized | Instructor, Admin | — | Delete an exam. |
| `PATCH` | `/exams/{id:int}/publish` | Authorized | Instructor | — | Publish/unpublish an exam. |
| `POST` | `/exams/generate/{subjectId:int}` | Authorized | Student | — | Generate an exam for a subject (query `count`, default 10). |
| `GET` | `/exams/available` | Authorized | any | — | Get published exams available for students to take. |

---

## AttemptsController — `api/attempts`

| Method | Endpoint | Auth | Roles | Body | Description |
|--------|----------|------|-------|------|-------------|
| `POST` | `/attempts/start/{examId:int}` | Authorized | Student | — | Start (or resume) an attempt for an exam. Enforces server-side time-limit: expired attempts are marked `Expired` and count toward the attempt limit. |
| `GET` | `/attempts/{attemptId:int}` | Authorized | Student | — | Get an in-progress attempt for taking (questions + order). Rejects if expired. |
| `POST` | `/attempts/{attemptId:int}/submit` | Authorized | Student | `SubmitAttemptDto` | Submit answers. Enforces server-side deadline: if expired, marks `Expired` and rejects without accepting answers. |
| `GET` | `/attempts/mine` | Authorized | Student | — | Get the current student's attempts. |

> **Time-limit enforcement:** The deadline is `StartedAt + DurationMinutes`. If `DateTime.UtcNow >= deadline`, the attempt is marked `Expired`, `SubmittedAt` is set, and changes are saved. No answers are accepted or graded after expiry.

---

## QuestionsController — `api/questions`

| Method | Endpoint | Auth | Roles | Body | Description |
|--------|----------|------|-------|------|-------------|
| `GET` | `/questions` | Authorized | Instructor | — | Get the instructor's question bank. |
| `POST` | `/questions` | Authorized | Instructor | `CreateQuestionDto` | Add a question to the bank. |
| `PUT` | `/questions/{id:int}` | Authorized | Instructor | `CreateQuestionDto` | Update a question. |
| `DELETE` | `/questions/{id:int}` | Authorized | Instructor | — | Delete a question. |

---

## ReviewController — `api/review`

| Method | Endpoint | Auth | Roles | Body | Description |
|--------|----------|------|-------|------|-------------|
| `GET` | `/review/exams/{examId:int}/attempts` | Authorized | Instructor | — | Get submitted attempts awaiting essay review for an exam. |
| `GET` | `/review/attempts/{attemptId:int}` | Authorized | Instructor | — | Get a single attempt for review. |
| `POST` | `/review/attempts/{attemptId:int}/grade` | Authorized | Instructor | `List<GradeEssayDto>` | Grade essay answers for an attempt. |
| `POST` | `/review/attempts/{attemptId:int}/finalize` | Authorized | Instructor | — | Finalize an attempt (compute final score/pass). |

---

## SubjectsController — `api/subjects`

| Method | Endpoint | Auth | Roles | Body | Description |
|--------|----------|------|-------|------|-------------|
| `GET` | `/subjects` | Authorized | any | — | List all subjects. |
| `POST` | `/subjects` | Authorized | Admin | `SubjectDto` | Create a subject. |
| `PUT` | `/subjects/{id:int}` | Authorized | Admin | `SubjectDto` | Update a subject. |
| `DELETE` | `/subjects/{id:int}` | Authorized | Admin | — | Delete a subject. |

---

## Roles

| Role | Can |
|------|-----|
| `Student` | Start/take/submit attempts; view own attempts. |
| `Instructor` | Manage own exams/questions; review/grade attempts; view users. |
| `Admin` | Manage any exam; manage subjects; view users. |

---

## Build / Run Notes

The auth changes compile cleanly. The solution reports **4 pre-existing build errors** in unrelated files (`AttemptService` / `ExamService` interface mismatches) that were present before this work and are not related to authentication:

- `AttemptService` does not implement `IAttemptService.GenerateExamAsync` / `SaveProgressAsync`
- `ExamService` does not implement `IExamService.UpdateExamAsync` / `DeleteExamAsync`

These must be resolved separately before the whole solution builds/runs. Once resolved, run:

```
dotnet run --project ExamSystem.API
```

The API listens on the configured URLs (see `launchSettings.json` / `ASPNETCORE_URLS`). OpenAPI docs are available at `/openapi/v1.json` in Development.
