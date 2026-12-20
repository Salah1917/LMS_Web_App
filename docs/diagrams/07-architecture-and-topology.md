# 07 — Architecture & Topology (C4 Context, Container, Event Topology)

## C4 Level 1 — System context

```mermaid
flowchart LR
  Student((Student / Customer))
  Instructor((Instructor / Author))
  Admin((Administrator))
  StripeExt((Stripe))
  SMTPext((SMTP Provider))
  Student -->|"HTTPS REST via API host"| SYS[LMS Backend System]
  Instructor -->|"HTTPS REST course APIs"| SYS
  Admin -->|"HTTPS REST admin APIs"| SYS
  StripeExt -->|"Signed webhooks"| SYS
  SYS -->|"SMTP email"| SMTPext
  SYS -->|"PaymentIntents / refunds"| StripeExt
```

## C4 Level 2 — Containers (single deployable host)

```mermaid
flowchart TB
  subgraph EDGE["Edge"]
    GW[LMS API Host :8080<br/>JWT, rate limit, CORS, health, metrics]
  end
  subgraph MODS["Modules (isolated)"]
    AUTH[Auth Module<br/>auth schema]
    USR[Users Module<br/>users schema]
    CRS[Courses Module<br/>courses schema]
    MED[Media Module<br/>media schema]
    ENR[Enrollment Module<br/>enrollment schema]
    PAY[Payments Module<br/>payments schema]
    PROG[Progress Module<br/>progress schema]
    CERT[Certificates Module<br/>certificates schema]
    NOT[Notifications Module<br/>notifications schema]
    AN[Analytics Module<br/>analytics schema]
    QZ[Quizzes Module<br/>quizzes schema]
  end
  subgraph DATA["Data stores"]
    SQL[(SQL Server<br/>one DB, 11 schemas)]
    RED[(Redis<br/>cache + rate windows)]
    MIN[(MinIO S3<br/>video assets + resources)]
  end
  GW --> AUTH
  GW --> USR
  GW --> CRS
  GW --> MED
  GW --> ENR
  GW --> PAY
  GW --> PROG
  GW --> CERT
  GW --> NOT
  GW --> AN
  GW --> QZ
  GW -.->|"POST /api/payments/webhook only"| PAY
  AUTH & USR & CRS & MED & ENR & PAY & PROG & CERT & NOT & AN & QZ --> SQL
  USR & ENR & CRS --> RED
  MED --> MIN
  GW --> RED
```

All 11 modules are implemented (`11/11`); `Lms.Modules.Quizzes` is the last
module to land and depends only on `Lms.SharedKernel`.

## Module dependency / isolation

```mermaid
flowchart LR
  HOST[Lms.Api<br/>Composition Root]
  SK[Lms.SharedKernel<br/>Domain primitives only]
  AUTH[Auth Module]
  USR[Users Module]
  CRS[Courses Module]
  MED[Media Module]
  ENR[Enrollment Module]
  PAY[Payments Module]
  PROG[Progress Module]
  CERT[Certificates Module]
  NOT[Notifications Module]
  AN[Analytics Module]
  QZ[Quizzes Module<br/>quizzes schema,<br/>SharedKernel only]
  ADAPTERS[Lms.Api host adapters<br/>IQuizLessonAccess<br/>IQuizLessonCompletion<br/>ICertificateRequiredQuizzes]
  HOST --> AUTH
  HOST --> USR
  HOST --> CRS
  HOST --> MED
  HOST --> ENR
  HOST --> PAY
  HOST --> PROG
  HOST --> CERT
  HOST --> NOT
  HOST --> AN
  HOST --> QZ
  HOST -.->|"cross-module seams"| ADAPTERS
  ADAPTERS -.->|"IEnrollmentApi.CanAccess<br/>IProgressApi.CompleteLessonAsync<br/>QuizSubmitted gate"| QZ
  AUTH --> SK
  USR --> SK
  CRS --> SK
  MED --> SK
  ENR --> SK
  PAY --> SK
  PROG --> SK
  CERT --> SK
  NOT --> SK
  AN --> SK
  QZ --> SK
  linkStyle 11,12,13,14,15,16,17,18,19,20,21,22,23 stroke-width:2px,color:#666
  linkStyle 0,1,2,3,4,5,6,7,8,9,10 stroke:#0066cc
```

## Event topology (in-process MediatR)

```mermaid
flowchart LR
  AUTH[Auth] -->|"UserRegistered<br/>InstructorApproved<br/>PasswordResetRequested"| BUS{{MediatR In-Process}}
  BUS --> USR[Users]
  BUS --> NOT[Notifications]
  CRS[Courses] -->|"CoursePublished<br/>CourseUnpublished<br/>ReviewCreated/Updated/Deleted<br/>VideoProcessed"| BUS
  BUS --> AN[Analytics]
  BUS --> ENR[Enrollment]
  BUS --> PROG[Progress]
  ENR -->|"CourseEnrolled<br/>EnrollmentRevoked"| BUS
  BUS --> CERT[Certificates]
  PROG -->|"LessonCompleted<br/>CourseCompleted"| BUS
  BUS --> PAY[Payments]
  PAY -->|"PaymentSucceeded<br/>PaymentFailed<br/>PaymentRefunded<br/>SubscriptionPastDue"| BUS
  QZ[Quizzes] -->|"QuizSubmitted<br/>(shared Lms.SharedKernel contract)"| BUS
  BUS --> QZ
```

## Checkout runtime topology (sync + async)

```mermaid
flowchart LR
  GW[API Host] --> ENR[Enrollment Module]
  ENR -->|"checkout: course price"| CRS[Courses Module]
  ENR -->|"access check"| ENR
  ENR -->|"create PaymentIntent"| PAY[Payments Module]
  PAY --> ST[Stripe]
  ST -->|"webhook via API host"| GW
  ENR -->|"publish CourseEnrolled"| BUS{{MediatR}}
  BUS --> PROG[Progress Module]
  BUS --> NOT[Notifications Module]
  BUS --> AN[Analytics Module]
```

## DevOps hand-off guide

> Reference for whoever owns Compose/CI/monitoring. This branch changes no
> infra files; the table below is the contract they must satisfy.

**Images & ports.** The single API container listens on `8080`. Host `3000 →
8080` (or direct `8080`). Direct-debug host port: `5000 → 8080`. Infra:
SQL Server `1434 → 1433`, Redis `6379`, RabbitMQ `5672` + UI `15672`,
Elasticsearch `9200`, MinIO `9000` + console `9001`, MailHog `1025`/`8025`.

**Databases.** Create one database before first boot with schemas:
`auth`, `users`, `courses`, `media`, `enrollment`, `payments`, `progress`,
`certificates`, `notifications`, `analytics`, `quizzes`. Services do **not**
auto-migrate — run `dotnet ef database update` per module migration after
creation.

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
