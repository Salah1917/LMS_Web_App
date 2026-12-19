# Architecture — LMS Modular Monolith

## Service boundaries

Each module owns its data exclusively — no cross-module SQL joins, no shared
tables. Others interact only via public `I{Module}Api` facades or in-process
MediatR notifications.

| Module | Boundary | Store |
|---|---|---|
| Auth | Identities, credentials, tokens, OTP, lockout, instructor applications | `auth` schema |
| Users | Profiles, addresses, instructor profiles, audit log | `users` schema |
| Courses | Catalog, sections, lessons, categories, reviews | `courses` schema |
| Media | Video assets, HLS renditions, lesson resources, images | `media` schema |
| Enrollment | Entitlements, refund requests, access guard | `enrollment` schema |
| Payments | Checkout intents, Stripe webhooks, subscriptions, earnings ledger | `payments` schema |
| Progress | Lesson completion, playback position, course progress, quiz results | `progress` schema |
| Certificates | Issuance, verification codes, PDF storage references | `certificates` schema |
| Notifications | In-app log, preferences, delivery log | `notifications` schema |
| Analytics | Read-model projections: enrollments, course metrics, ratings | `analytics` schema |
| Quizzes | Quiz versions, questions, attempts, grading snapshots, instructor results | `quizzes` schema |

## Synchronous HTTP (internal)

Cross-module reads go through `I{Module}Api` facades, registered in `Lms.Api`
as composition-root adapters. No module references another module or `Lms.Api`.

- Enrollment → Courses (catalog reads via `ICourseCatalog`)
- Enrollment → Progress (batched progress lookup via `IProgressLookup`)
- Progress → Courses (lesson catalog via `ICourseLessonCatalog`)
- Progress → Enrollment (access check via `IEnrollmentAccess`)
- Payments → Courses (pricing via `ICourseCatalog`)
- Certificates → Courses/Users (metadata via `ICertificateMetadataProvider`)
- Quizzes → Enrollment (course access via `IEnrollmentApi.CanAccess`)
- Quizzes → Courses (ownership check via `CoursesDbContext` in the host adapter)
- Quizzes → Progress (passing a quiz lesson calls `IProgressApi.CompleteLessonAsync`, idempotent)
- Certificates → Quizzes (issuance gate via `ICertificateRequiredQuizzes`)

## Asynchronous events (MediatR in-process)

Every module publishes domain events as `INotification` messages. Handlers run
in-process within the same transaction boundary where applicable.

| Event | Publisher | Consumers |
|---|---|---|
| `UserRegistered` | Auth | Users, Notifications |
| `InstructorApproved` | Auth | Users, Notifications |
| `CoursePublished` | Courses | Enrollment, Progress, Notifications, Analytics |
| `CourseUnpublished` | Courses | Enrollment, Progress, Notifications, Analytics |
| `ReviewCreated/Updated/Deleted` | Courses | Notifications, Analytics |
| `VideoProcessed` | Media | Courses, Notifications, Analytics |
| `VideoProcessingFailed` | Media | Notifications |
| `CourseEnrolled` | Enrollment | Progress, Notifications, Analytics |
| `LessonCompleted` | Progress | Courses, Analytics, Notifications |
| `CourseCompleted` | Progress | Certificates, Notifications, Analytics |
| `QuizSubmitted` | Quizzes | Progress, Certificates, Notifications, Analytics |
| `CertificateIssued` | Certificates | Notifications, Analytics |
| `EnrollmentRevoked` | Enrollment | Progress, Notifications, Analytics |
| `PaymentSucceeded` | Payments | Enrollment, Notifications, Analytics |
| `PaymentFailed` | Payments | Notifications |
| `PaymentRefunded` | Payments | Enrollment, Notifications, Analytics |
| `SubscriptionPastDue` | Payments | Notifications |

## Caching

| Cache | Owner | TTL | Notes |
|---|---|---|---|
| Instructor public profile | Users | 5 minutes | Invalidated on profile update / course publish |
| Category list | Courses | 10 minutes | Invalidated on category create/update/delete |
| Enrollment access | Enrollment | 60 seconds | Invalidated on enrollment / subscription change |
| Public course list | Courses | 60 seconds | Key = hash of query string |

## Request pipeline (host)

Middleware order in `Lms.Api/Program.cs`:

1. Exception handler → ProblemDetails
2. Correlation ID middleware: assigns/propagates `X-Request-Id`,
   echoes on response header, enriches Serilog `LogContext`
3. Status code pages
4. Authentication (JWT bearer / test scheme)
5. Authorization (role/policy-based)
6. [Non-Testing only] Rate limiting: global per-IP fixed window +
   named `auth`/`write` policies
7. [Non-Testing only] HTTP metrics instrumentation (prometheus-net)
8. Controllers
9. Health checks: `/health` (live), `/ready` (ready)
10. [Non-Testing only] Metrics endpoint: `/metrics`

## DevOps hand-off guide

> Reference for whoever owns Compose/CI/monitoring. This branch changes no
> infra files; the table below is the contract they must satisfy.

**Images & ports.** The single API container listens on `8080`. Host `3000 →
8080` (or direct `8080`). Direct-debug host port: `5000 → 8080`. Infra:
SQL Server `1434 → 1433`, Redis `6379`, RabbitMQ `5672` + UI `15672`,
Elasticsearch `9200`, MinIO `9000` + console `9001`, MailHog `1025`/`8025`.

**Databases.** Create before first boot: one database with schemas `auth`,
`users`, `courses`, `media`, `enrollment`, `payments`, `progress`,
`certificates`, `notifications`, `analytics`. Services do **not** auto-migrate
— run `dotnet ef database update` per module migration after creation.

**Required environment variables** (`Section__Key` naming). Shared:
`ConnectionStrings__DefaultConnection`, `Jwt__Secret` (≥32 chars),
`Jwt__Issuer=lms-auth`, `Jwt__Audience=lms-api`,
`InternalApi__Key` (identical on internal callers/callees),
`RabbitMq__Host/Port/VirtualHost/Username/Password`, `Redis__Url`,
`Messaging__UseOutbox=true`. Payment adds `Stripe__SecretKey`,
`Stripe__WebhookSecret`, `Stripe__PublishableKey`. Notification adds
`Smtp__Host/Port/Username/Password/From`. Media adds
`Minio__Endpoint/AccessKey/SecretKey`, `Media__Bucket=lms-assets`,
`Media__MaxUploadBytes`.

**Health & readiness.** The API exposes `GET /health` (self),
`GET /ready` (dependencies), `GET /metrics` on `:8080`. Compose healthchecks
should poll `/health`. **Scraping**: Prometheus targets the API at `:8080`
with a `service` label; metric names are the prometheus-net defaults
(`http_requests_received_total{code,method}`,
`http_request_duration_seconds_bucket`, `process_working_set_bytes`,
`process_cpu_seconds_total`).
