# Requirements — LMS Modular Monolith

## Functional requirements

### FR-1 — Authentication & identity lifecycle (Auth module, `auth` schema)

- FR-1.1 Register with email/password/full name/role creates a `Pending`
  identity and publishes `UserRegistered` + `OtpRequested`.
- FR-1.2 Email OTP verification (`verify-otp`, `resend-otp`) activates the
  account; OTP codes stored hashed with expiry and attempt counting.
- FR-1.3 Login verifies BCrypt (cost 12) password hash, issues 15-minute JWT
  access token plus rotating refresh token (7 days, SHA-256 hashed, reuse-detecting
  token family).
- FR-1.4 Five failed logins lock account (`LockoutUntil`); every attempt
  recorded in `login_attempts`.
- FR-1.5 Refresh rotates token; replaying revoked token revokes whole family.
- FR-1.6 `logout` revokes presented refresh token; `logout-all` revokes all sessions.
- FR-1.7 Forgot/reset password issues single-use hashed expiring token via
  `PasswordResetRequested` event.
- FR-1.8 Instructor registration creates pending `instructor_application`; admin
  approval adds `instructor` role.

### FR-2 — User profiles & addresses (Users module, `users` schema)

- FR-2.1 Authenticated users read/update profile (`GET/PUT /api/users/me`).
- FR-2.2 Users CRUD own addresses; at most one default; foreign address → 404.
- FR-2.3 Public instructor profile with course count, student count, avg rating;
  5-minute cache; invalidated on update/publish.
- FR-2.4 Admins list users and change status; audit-logged; banning revokes
  refresh tokens.

### FR-3 — Catalog & course authoring (Courses module, `courses` schema)

- FR-3.1 Anyone may browse/filter/search published courses.
- FR-3.2 Instructors author courses with sections/lessons; drafts invisible
  until published.
- FR-3.3 Publish requires title, description, thumbnail, ≥1 section, ≥3 lessons,
  all videos ready; emits `CoursePublished`.
- FR-3.4 Categories with tree; admin CRUD with validation.
- FR-3.5 Reviews: only enrolled ≥20% progress can write; rating 1-5.

### FR-4 — Media & video (Media module, `media` schema)

- FR-4.1 Instructors upload video to object storage via presigned URL.
- FR-4.2 Transcoding worker produces HLS renditions; publishes `VideoProcessed`
  or `VideoProcessingFailed`.
- FR-4.3 Enrolled students (or preview viewers) get signed streaming URLs
  valid 4 hours.
- FR-4.4 Lesson resources (PDF/ZIP/DOCX) with magic-byte validation; <50 MB.

### FR-5 — Enrollment (Enrollment module, `enrollment` schema)

- FR-5.1 Students enroll in free courses directly; paid courses require checkout.
- FR-5.2 `PaymentSucceeded` creates enrollment (`source='purchase'`); `PaymentRefunded`
  revokes enrollment.
- FR-5.3 My Learning lists enrollments with progress percent (batched lookup).
- FR-5.4 Access guard (`CanAccess`) used by streaming/resources/quizzes/progress;
  60-second cached decisions.
- FR-5.5 Refund within 7 days, progress <20%.

### FR-6 — Payments (Payments module, `payments` schema)

- FR-6.1 Checkout creates Stripe PaymentIntent; zero-amount after coupon
  enrolls directly.
- FR-6.2 Stripe webhook verifies signature, dedupes event id, publishes
  `PaymentSucceeded`/`PaymentFailed`/`SubscriptionPastDue`.
- FR-6.3 Subscriptions: monthly/yearly plans, cancel-at-period-end, past-due grace.
- FR-6.4 Instructor earnings: append-only ledger, 20% default platform fee.

### FR-7 — Progress (Progress module, `progress` schema)

- FR-7.1 Mark/un-mark lesson complete; idempotent; publishes `LessonCompleted`.
- FR-7.2 Course completed at 100%; publishes `CourseCompleted` once.
- FR-7.3 Playback position with 90% auto-completion; buffered flush to SQL.
- FR-7.4 Course progress detail with quiz results and certificate reference.

### FR-7a — Quizzes (Quizzes module, `quizzes` schema)

- FR-7a.1 Instructors author quizzes and questions; ownership enforced (403 for
  non-owners). Question types: `single_choice` (exactly one correct option),
  `multiple_choice` (at least one), `true_false` (exactly two); invalid definitions
  return 422.
- FR-7a.2 Settings are snapshotted per version: pass percent, time limit,
  max attempts, shuffle questions/options, show answers after
  (`always`/`after_pass`/`never`). Editing a quiz with attempts creates a new
  `quiz_version` instead of mutating graded history.
- FR-7a.3 Students start/resume attempts; max-attempt cap returns 403 with
  `attempts_used`/`max_attempts`; shuffled order is persisted; correctness is
  never exposed before submission.
- FR-7a.4 Submission grades on the server clock, enforces one submission per
  attempt (409), flags `timed_out` after the grace period, supports optional
  proportional credit for `multiple_choice` (all-or-nothing by default), respects
  `show_answers_after`, and publishes `QuizSubmitted`.
- FR-7a.5 Instructor results report per-student best/average/pass rate and
  per-question correctness. Passing a quiz lesson marks the lesson complete
  idempotently via `IProgressApi`; certificates gate issuance on
  `ICertificateRequiredQuizzes`.

### FR-8 — Certificates (Certificates module, `certificates` schema)

- FR-8.1 One certificate per user/course on `CourseCompleted`; snapshot metadata;
  12-char base32 verification code.
- FR-8.2 Owner-only signed download URL (15-minute expiry).
- FR-8.3 Public verification endpoint (`verify/{code}`).

### FR-9 — Notifications (Notifications module, `notifications` schema)

- FR-9.1 In-app notification list with read/unread state and pagination.
- FR-9.2 Preferences gate promotional vs transactional delivery.
- FR-9.3 Event handlers for all core domain events; MailKit-ready sender seam.

### FR-10 — Analytics (Analytics module, `analytics` schema)

- FR-10.1 Instructor overview: 30-day trend, total students, revenue, avg rating.
- FR-10.2 Course analytics: completions, revenue, drop-off, rating.
- FR-10.3 Paginated student list with CSV export.
- FR-10.4 Admin platform stats: top courses, top instructors.

### FR-11 — Cross-cutting (Lms.Api host)

- FR-11.1 `/health` (self), `/ready` (dependencies), `/metrics` (Prometheus).
- FR-11.2 `X-Request-Id` correlation propagated end-to-end; echoed on response.
- FR-11.3 Rate limiting: global per-IP fixed window (1000/min); auth 30/min; write 100/min.
- FR-11.4 Structured Serilog logging with correlation enrichment across managers,
  handlers, controllers; no PII/tokens/secrets in logs.
- FR-11.5 OpenAPI in Development; snake_case JSON; RFC 7807 ProblemDetails.

## Non-functional requirements

| Area | Requirement |
|---|---|
| Security | JWT HS256 ≥32 chars; BCrypt cost-12; tokens hashed at rest; RBAC via `role`; secrets via `Section__Key` env vars |
| Rate limiting | Global per-IP fixed window 1000/min; `auth` 30/min; `write` 100/min |
| Consistency | One DbContext/schema per module; no cross-module table reads; events replace shared writes; append-only ledgers |
| Caching | `IMemoryCache`: instructor profiles (5 min), categories (10 min), enrollment access (60 s) |
| Resilience | Idempotent event handlers; unique constraints; idempotency keys |
| Observability | Serilog structured logs with `X-Request-Id`; `/health`, `/ready`, `/metrics`; rate-limit metrics |
| API style | snake_case JSON; RFC 7807 ProblemDetails; 400/401/403/404/409/413/422/429/502/503 |
| Data | SQL Server per module schema; Guid PKs; snake_case tables/columns; `DateTimeOffset` UTC |

## Excluded from scope

- **Quizzes**: Scaffolded `IQuizzesApi` seam only; implementation deferred.
- **ExaminationSystem**: Inspected at high level only; no code/entities copied;
  integration via public module seams at the end.
- **Docker/Compose/K8s/CI/CD**: Bootstrapped only; no production infra changes.
- **Hangfire**: Planned for background jobs; not wired in this release.
