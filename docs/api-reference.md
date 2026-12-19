# API Reference — LMS Modular Monolith

All public traffic enters through the single ASP.NET Core host. JSON is
`snake_case` in both directions. Errors are RFC 7807 `ProblemDetails`
(`type`, `title`, `status`, `detail`, plus `errors` on validation failures).

**Auth columns.** `Public` = no token. `User` = any valid JWT
(`authenticated` policy). `Admin` = JWT with `role=admin`. `Instructor` =
JWT with `role=instructor`.

**Rate tiers (host).** Global per-IP fixed window 1000/min; `auth` 30/min on
`/api/auth/*`; `write` 100/min on mutating endpoints. Every response carries
`X-RateLimit-Limit/Remaining/Reset`; `429` adds `Retry-After`.
`X-Request-Id` is echoed when supplied, generated otherwise.

## Root plane

| Method & path | Auth | Tier | Notes |
|---|---|---|---|
| `GET /` | Public | public | `{ service, status }` |
| `GET /health` | Public | public | Self health check |
| `GET /ready` | Public | public | Readiness check |
| `GET /metrics` | Public | public | Prometheus exposition |
| `GET /openapi/{v}` | Public | public | OpenAPI (Development only) |

## AuthService (`/api/auth`)

| Method & path | Auth | Tier | Request → Response (snake_case) |
|---|---|---|---|
| `POST /api/auth/register` | Public | auth | `{email, password, full_name, role}` → `201 {user_id, email, status:"pending"}` |
| `POST /api/auth/verify-otp` | Public | auth | `{email, code}` → `200` activates account |
| `POST /api/auth/resend-otp` | Public | auth | `{email}` → `200` (uniform, anti-enumeration) |
| `POST /api/auth/login` | Public | auth | `{email, password}` → `200 {access_token, refresh_token, token_type, expires_in}` |
| `POST /api/auth/refresh` | Public | auth | `{refresh_token}` → `200` rotated pair; reuse ⇒ family revoked |
| `POST /api/auth/logout` | Public | auth | `{refresh_token}` → `204` |
| `POST /api/auth/logout-all` | User | auth | → `204` all sessions revoked |
| `POST /api/auth/forgot-password` | Public | auth | `{email}` → `200` uniform |
| `POST /api/auth/reset-password` | Public | auth | `{token, new_password}` → `200`, all sessions revoked |
| `GET /api/admin/instructor-applications` | Admin | — | Paged list of pending applications |
| `PUT /api/admin/instructor-applications/{id}` | Admin | — | `{status, reason?}` → approve/reject |

## UserService (`/api/users`, `/api/instructors`, `/api/admin/users`)

| Method & path | Auth | Notes |
|---|---|---|
| `GET /api/users/me` | User | Own profile |
| `PUT /api/users/me` | User | Update profile; email not changeable; bio ≤1000 |
| `GET /api/instructors/{id}` | Public | Public instructor profile; 5-min cache |
| `GET /api/admin/users` | Admin | Paged list; `?role=`, `?status=`, `?search=` filters |
| `PUT /api/admin/users/{id}/status` | Admin | `active/suspended/banned`; audit-logged; revokes refresh tokens |

## CourseService (`/api/courses`, `/api/instructor/courses`, `/api/categories`, `/api/courses/{id}/reviews`)

| Method & path | Auth | Notes |
|---|---|---|
| `GET /api/courses` | Public | Paginated search; published only; filters `q`, `category`, `level`, `price`, `rating`, `sort` |
| `GET /api/courses/{slug}` | Public | Full curriculum; drafts visible to owner/admin only |
| `GET /api/lessons/{id}/preview` | Public | Signed preview URL for preview lessons |
| `POST /api/instructor/courses` | Instructor | Create draft course; unique slug; price cap |
| `PUT /api/instructor/courses/{id}` | Instructor | Owner-only; price changes don't affect existing enrollments |
| `GET /api/instructor/courses` | Instructor | List own courses |
| `POST/PUT/DELETE /api/instructor/courses/{id}/sections` | Instructor (owner) | Section CRUD |
| `POST/PUT/DELETE /api/instructor/sections/{id}/lessons` | Instructor (owner) | Lesson CRUD; types: video, article, quiz, resource |
| `PUT /api/instructor/courses/{id}/reorder` | Instructor (owner) | Reorder sections/lessons in one transaction |
| `POST /api/instructor/courses/{id}/publish\|unpublish` | Instructor (owner) | Publish requires ≥1 section, ≥3 lessons, all videos ready |
| `GET/POST/PUT/DELETE /api/categories` | Public/Admin | Category tree with course counts |
| `GET/POST/PUT/DELETE /api/courses/{id}/reviews` | Student/Public | Only enrolled ≥20% progress can write; rating 1-5 |

## MediaService (`/api/media`, `/api/instructor/lessons/{id}`)

| Method & path | Auth | Notes |
|---|---|---|
| `POST /api/instructor/lessons/{id}/video/upload-url` | Instructor (owner) | Presigned upload URL; MP4/MOV/WebM; size limit |
| `POST /api/instructor/lessons/{id}/video/complete` | Instructor (owner) | Verify object; set `processing`; enqueue transcoding; 202 |
| `GET /api/instructor/lessons/{id}/video` | Instructor (owner) | `{ state, progress_percent, duration_seconds, error? }` |
| `GET /api/lessons/{id}/stream` | Enrolled student | `{ playlist_url, expires_at }`; signed 4-hour URL |
| `POST /api/instructor/lessons/{id}/resources` | Instructor (owner) | Upload PDF/ZIP/DOCX; magic-byte validation; <50 MB |
| `GET /api/lessons/{id}/resources` | Enrolled student | Signed download URLs |
| `POST /api/media/images` | Admin | Upload thumbnail/avatar; ImageSharp variants |

## EnrollmentService (`/api/enrollments`, `/api/courses/{id}/enroll`)

| Method & path | Auth | Notes |
|---|---|---|
| `POST /api/courses/{id}/enroll` | Student | Free: 201; Paid: 402 with checkout_url; Already enrolled: 409 |
| `GET /api/enrollments/me` | Student | Paginated; `?status=in_progress\|completed\|all` |
| `GET /api/enrollments/courses/{id}/access` | Student | Access check result |
| `POST /api/enrollments/{id}/refund` | Student | Within 7 days, progress <20%; 422 otherwise |

## PaymentService (`/api/payments`, `/api/plans`, `/api/subscriptions`, `/api/instructor/earnings`)

| Method & path | Auth | Notes |
|---|---|---|
| `POST /api/payments/checkout` | Student | `{course_id, coupon_code?}` → `{payment_intent_id, client_secret}` |
| `POST /api/payments/webhook` | Public★ | ★Stripe-signed only; HMAC-verified; deduped |
| `GET /api/plans` | Public | Monthly/yearly plans |
| `POST /api/subscriptions` | Student | Create Stripe subscription; client secret for first invoice |
| `GET/DELETE /api/subscriptions/me` | Student | Cancel at period end; 409 duplicate active |
| `GET /api/instructor/earnings` | Instructor | `{total_gross, total_earned, pending, paid_out}` |
| `GET /api/instructor/earnings/transactions` | Instructor | Paginated append-only ledger |

## ProgressService (`/api/lessons/{id}`, `/api/courses/{id}/progress`, `/api/courses/{id}/continue`)

| Method & path | Auth | Notes |
|---|---|---|
| `POST/DELETE /api/lessons/{id}/complete` | Enrolled student | Upsert completion; publish `LessonCompleted`/`CourseCompleted` |
| `PUT /api/lessons/{id}/position` | Enrolled student | `{position_seconds}`; auto-complete at ≥90% |
| `GET /api/courses/{id}/progress` | Enrolled student | `{progress_percent, completed_lesson_ids, quiz_results, certificate_id?, last_activity_at}` |
| `GET /api/courses/{id}/continue` | Enrolled student | `{lesson_id, position_seconds}` |

## QuizzesService (`/api/quizzes`, `/api/instructor/quizzes`, `/api/quiz-attempts`)

| Method & path | Auth | Tier | Notes |
|---|---|---|---|
| `POST /api/instructor/quizzes` | Instructor | write | `{course_id, lesson_id?, title, settings}` → `201 {id, ...}`; 403 unless course owner |
| `GET /api/instructor/quizzes/{id}` | Instructor | public | Authoring view including correct options; 403 for non-owners |
| `PUT /api/instructor/quizzes/{id}` | Instructor | write | Renames/updates settings; creates a new `quiz_version` when attempts exist |
| `POST /api/instructor/quizzes/{id}/questions` | Instructor | write | `{type, text, points, sort_order, options[], partial_credit?}`; `single_choice` needs exactly 1 correct option, `multiple_choice` ≥1, `true_false` exactly 2 options; invalid → `422` |
| `PUT /api/instructor/quizzes/{id}/questions/{questionId}` | Instructor | write | Edits the question; versioned first when attempts exist |
| `DELETE /api/instructor/quizzes/{id}/questions/{questionId}` | Instructor | write | `204` |
| `GET /api/instructor/quizzes/{id}/results` | Instructor | public | Per-student best/average/pass rate and per-question correctness; 403 for non-owners |
| `POST /api/quizzes/{id}/attempts` | Enrolled student | write | Starts or resumes an unexpired attempt; `403 {attempts_used, max_attempts}` at cap; never returns `is_correct` |
| `POST /api/quiz-attempts/{id}/submit` | Attempt owner | write | Server-clock grading; `409` on resubmit, `403` for non-owner; `timed_out` after grace; `show_answers_after` controls answer disclosure; publishes `QuizSubmitted` |
| `GET /api/quizzes/{id}/attempts/me` | Enrolled student | public | Submitted attempts for the caller |

Settings snapshot: `pass_percent`, `time_limit_minutes`, `max_attempts`,
`shuffle_questions`, `shuffle_options`, `show_answers_after`
(`always`/`after_pass`/`never`). `multiple_choice` grading is all-or-nothing by
default; set `partial_credit=true` on a question for proportional credit.
Passing a quiz lesson marks the lesson complete through `IProgressApi`
(idempotent, recomputes `progress_percent` and `CourseCompleted`). Certificate
issuance is gated by `ICertificateRequiredQuizzes`.

## CertificateService (`/api/certificates`)

| Method & path | Auth | Notes |
|---|---|---|
| `GET /api/certificates/me` | User | Own certificates, newest first |
| `GET /api/certificates/{id}/download` | Owner | Signed URL, 15-minute expiry; 403 for non-owners |
| `GET /api/certificates/verify/{code}` | Public | `{valid, student_name, course_title, issued_at}` |

## NotificationService (`/api/notifications`, `/api/users/me/notification-settings`)

| Method & path | Auth | Notes |
|---|---|---|
| `GET /api/notifications` | User | `?unread=true`; pagination; `unread_count` |
| `PUT /api/notifications/{id}/read` | User | Owner-only; 403/404 |
| `PUT /api/notifications/read-all` | User | Mark all read |
| `GET/PUT /api/users/me/notification-settings` | User | Preferences; 422 validation |

## AnalyticsService (`/api/instructor/analytics`, `/api/admin/analytics`)

| Method & path | Auth | Notes |
|---|---|---|
| `GET /api/instructor/analytics/overview` | Instructor | 30-day trend, total students, revenue, avg rating |
| `GET /api/instructor/analytics/courses/{id}` | Instructor (owner) | `?from=&to=`; completions, revenue, drop-off, rating |
| `GET /api/instructor/analytics/courses/{id}/students` | Instructor (owner) | `?search=&sort=&format=csv` |
| `GET /api/admin/analytics` | Admin | Platform stats; top courses/instructors |

## Status-code catalogue

| Code | Meaning |
|---|---|
| `400` | Validation failures, malformed JSON |
| `401` | Missing/expired/invalid JWT |
| `403` | Authenticated but not authorized |
| `404` | Entity absent or not owned by caller |
| `409` | Conflict: already enrolled, duplicate slug, idempotency mismatch |
| `413` | Payload too large |
| `422` | Business-rule violation |
| `429` | Rate limit exceeded |
| `502` | Downstream unavailable |
