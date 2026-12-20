# SRS — LMS Modular Monolith

Software Requirements Specification for the Learning Management System
(LMS) backend. Adapted from the E-commerce project structure; domain concepts
changed from retail to education.

## 1. Introduction

### 1.1 Purpose

The LMS is a modular monolith backend for managing online courses, student
enrollment, progress tracking, certificates, payments, and analytics. It
exposes a single ASP.NET Core API with strict module boundaries, one
DbContext/schema per module, and in-process MediatR notifications.

### 1.2 Scope

In scope: Auth, Users, Courses, Media, Enrollment, Payments, Progress,
Certificates, Notifications, Analytics.
Out of scope: Quizzes (scaffolded seam only), ExaminationSystem (inspected
only, no code copied), Docker/Compose/K8s/CI/CD beyond bootstrapping.

### 1.3 Definitions

| Term | Meaning |
|---|---|
| Module | A self-contained feature area with its own schema, DbContext, manager and public `I{Module}Api` facade |
| Schema | SQL Server schema owned exclusively by one module |
| Seam | An interface or abstraction that keeps a module from referencing another module directly |
| Event | In-process MediatR `INotification` published by one module and consumed by others |

## 2. Functional Requirements

### FR-1 — Authentication & identity lifecycle

- FR-1.1 Register with email/password/full name/role creates a `Pending`
  identity and publishes `UserRegistered` + `OtpRequested`.
- FR-1.2 Email OTP verification (`verify-otp`, `resend-otp`) activates the
  account; OTP codes are stored hashed with expiry and attempt counting.
- FR-1.3 Login verifies a BCrypt (cost 12) password hash, issues a 15-minute
  JWT access token plus a rotating refresh token (7 days, SHA-256 hashed at
  rest, grouped in a reuse-detecting token family).
- FR-1.4 Five failed logins lock the account (`LockoutUntil`); every attempt
  is recorded in `login_attempts`.
- FR-1.5 Refresh rotates the token; replaying a revoked token revokes the
  whole family (`RevokedReason = reuse_detected`).
- FR-1.6 `logout` revokes the presented refresh token; `logout-all` revokes
  every session.
- FR-1.7 Forgot/reset password issues a single-use, hashed, expiring token
  delivered by `PasswordResetRequested` event.
- FR-1.8 Instructor registration creates a pending `instructor_application`;
  admin approval adds the `instructor` role.

### FR-2 — User profiles & addresses

- FR-2.1 Authenticated users read/update their profile (`GET/PUT /api/users/me`).
- FR-2.2 Users CRUD their own addresses with at most one default.
- FR-2.3 Public instructor profile (`GET /api/instructors/{id}`) with
  course count, student count, avg rating; 5-minute cache.
- FR-2.4 Admins list users and change status (audit-logged; banning revokes
  refresh tokens).

### FR-3 — Catalog & course authoring

- FR-3.1 Anyone may browse/filter/search published courses.
- FR-3.2 Instructors author courses with sections/lessons (video, article,
  quiz, resource); drafts invisible to students until published.
- FR-3.3 Publish requires title, description, thumbnail, ≥1 section, ≥3
  lessons, all videos ready; emits `CoursePublished`.
- FR-3.4 Categories with tree structure; admin CRUD with validation.
- FR-3.5 Reviews: only enrolled students with ≥20% progress can rate 1-5.

### FR-4 — Media & video

- FR-4.1 Instructors upload video directly to object storage via presigned URL.
- FR-4.2 Transcoding worker produces HLS renditions; publishes
  `VideoProcessed` or `VideoProcessingFailed`.
- FR-4.3 Enrolled students (or preview-lesson viewers) get signed streaming
  URLs valid for 4 hours.
- FR-4.4 Lesson resources (PDF, ZIP, DOCX) with magic-byte validation.

### FR-5 — Enrollment

- FR-5.1 Students enroll in free courses directly; paid courses require
  checkout.
- FR-5.2 `PaymentSucceeded` creates enrollment with `source='purchase'`;
  `PaymentRefunded` revokes enrollment.
- FR-5.3 My Learning lists enrollments with progress percent (batched lookup).
- FR-5.4 Access guard (`CanAccess`) used by streaming, resources, quizzes,
  progress; 60-second cached access decisions.
- FR-5.5 Refund requests within 7 days with progress <20%.

### FR-6 — Payments

- FR-6.1 Checkout creates a Stripe PaymentIntent; zero-amount after coupon
  enrolls directly.
- FR-6.2 Stripe webhook verifies signature, dedupes event id, publishes
  `PaymentSucceeded`/`PaymentFailed`/`SubscriptionPastDue`.
- FR-6.3 Subscriptions: monthly/yearly plans, cancel-at-period-end,
  past-due grace handling.
- FR-6.4 Instructor earnings: append-only ledger, 20% default platform fee.

### FR-7 — Progress

- FR-7.1 Mark/un-mark lesson complete; idempotent; publishes `LessonCompleted`.
- FR-7.2 Course completed at 100% progress; publishes `CourseCompleted` once.
- FR-7.3 Playback position with 90% auto-completion; buffered flush to SQL.
- FR-7.4 Course progress detail with quiz results and certificate reference.

### FR-7a — Quizzes

- FR-7a.1 Instructor quiz/question authoring with ownership enforcement (403 for
  non-owners). `single_choice` requires exactly one correct option,
  `multiple_choice` at least one, `true_false` exactly two; invalid input → 422.
- FR-7a.2 Per-version settings snapshot (pass percent, time limit, max attempts,
  shuffle toggles, show answers after). Edits to a quiz with attempts create a
  new version, preserving graded history.
- FR-7a.3 Start/resume attempts with persisted shuffled order; max-attempt cap
  → 403 with `attempts_used`/`max_attempts`; no `is_correct` leakage before submit.
- FR-7a.4 Server-clock grading, 409 on resubmission, `timed_out` grace flag,
  optional `multiple_choice` partial credit, `show_answers_after` disclosure,
  `QuizSubmitted` publication.
- FR-7a.5 Instructor results (per-student best/average/pass rate, per-question
  correctness); passing quiz lessons complete idempotently via `IProgressApi`;
  certificate issuance gated by `ICertificateRequiredQuizzes`.

### FR-8 — Certificates

- FR-8.1 One certificate per user/course on `CourseCompleted`; snapshot
  metadata; 12-char base32 verification code.
- FR-8.2 Owner-only signed download URL (15-minute expiry).
- FR-8.3 Public verification endpoint (`verify/{code}`).

### FR-9 — Notifications

- FR-9.1 In-app notification list with read/unread state and pagination.
- FR-9.2 Notification preferences gate promotional vs transactional delivery.
- FR-9.3 Event handlers for all core domain events; MailKit-ready sender seam.

### FR-10 — Analytics

- FR-10.1 Instructor overview: 30-day enrollment trend, total students,
  revenue, avg rating.
- FR-10.2 Course analytics: completions, revenue, drop-off, rating.
- FR-10.3 Paginated student list with CSV export.
- FR-10.4 Admin platform stats: top courses, top instructors.

### FR-11 — Cross-cutting

- FR-11.1 `/health` (self), `/ready` (dependencies), `/metrics` (Prometheus).
- FR-11.2 `X-Request-Id` correlation propagated end-to-end and echoed on response.
- FR-11.3 Rate limiting: global per-IP fixed window, plus named auth/write policies.
- FR-11.4 Structured Serilog logging with correlation enrichment across managers,
  handlers and controllers; no PII/tokens/secrets in log output.
- FR-11.5 OpenAPI in Development; snake_case JSON; RFC 7807 ProblemDetails.

## 3. Non-Functional Requirements

| Area | Requirement |
|---|---|
| Security | JWT (HS256, ≥32 char secret); BCrypt cost-12; tokens hashed at rest; RBAC via `role` claim; internal APIs protected by key; secrets via `Section__Key` env vars |
| Rate limiting | Global per-IP fixed window (1000/min); auth 30/min; write 100/min |
| Consistency | One DbContext/schema per module; no cross-module table reads; events replace shared writes; append-only ledgers |
| Caching | `IMemoryCache` for public instructor profiles (5 min), category lists, enrollment access (60s) |
| Resilience | Idempotent event handlers; unique constraints; idempotency keys |
| Observability | Serilog structured logs with `X-Request-Id`; `/health`, `/ready`, `/metrics`; rate-limit metrics |
| API style | snake_case JSON; RFC 7807 ProblemDetails; 400/401/403/404/409/413/422/429/502/503 |
| Data | SQL Server per module schema; Guid PKs; snake_case tables/columns; `DateTimeOffset` UTC |

## 4. Excluded from Scope

- **Quizzes**: Scaffolded as `IQuizzesApi` seam only; implementation deferred.
- **ExaminationSystem**: Inspected at high level only; no code or entities copied;
  integration via public module seams at the end.
- **Docker/Compose/K8s/CI/CD**: Bootstrapped only; no production infra changes.
- **Hangfire**: Planned for background jobs; not wired in this release.
