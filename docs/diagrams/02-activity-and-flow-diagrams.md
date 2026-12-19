# 02 — Activity & Swimlane Flow Diagrams

## Course enrollment & payment saga

```mermaid
flowchart TD
  A[Student submits enrollment / checkout] --> B{Course free?}
  B -->|yes| C[Create enrollment source=free]
  B -->|no| D[Create PaymentIntent via Stripe]
  D --> E[Return client_secret to student]
  E --> F[Student confirms card payment]
  F --> G{Stripe webhook}
  G -->|payment_intent.succeeded| H[PaymentSucceeded event]
  H --> I[Create enrollment source=purchase]
  I --> J[Publish CourseEnrolled]
  G -->|payment_intent.payment_failed| K[PaymentFailed event]
  K --> L[Notify student; no enrollment]
  J --> M[Progress module: initialize progress]
  J --> N[Notifications module: send welcome email]
```

## Registration, OTP, login lockout & refresh rotation

```mermaid
flowchart TD
  A[Register email + password + role] --> B[Create Pending identity, BCrypt-12 hash]
  B --> C[role=instructor?]
  C -->|yes| D[Create instructor_application pending]
  C -->|no| E[Publish UserRegistered + OtpRequested]
  D --> E
  E --> F[Email OTP via SMTP]
  F --> G{OTP valid and unexpired?}
  G -->|no, attempts left| F
  G -->|yes| H[Status = Active]
  H --> I[Login]
  I --> J{Password ok?}
  J -->|no| K[Record failed attempt, increment counter]
  K --> L{Failures >= 5?}
  L -->|yes| M[LockoutUntil set → 422]
  L -->|no| I
  J -->|yes| N[Issue access + refresh token family]
  N --> O[Refresh request]
  O --> P{Token current and unrevoked?}
  P -->|yes| Q[Rotate: revoke old, issue new in family]
  P -->|revoked token replayed| R[Reuse detected: revoke entire family]
  Q --> O
```

## Admin course publish flow

```mermaid
flowchart TD
  A[Instructor requests publish] --> B{Course valid?}
  B -->|no| B1[422 with all validation failures]
  B -->|yes| C[Set status=Published, published_at=now]
  C --> D[Publish CoursePublished event]
  D --> E[Enrollment: notify enrolled students]
  D --> F[Progress: initialize course progress]
  D --> G[Notifications: send course published email]
  D --> H[Analytics: upsert course metrics]
```

## Gateway request pipeline (single host)

```mermaid
flowchart TD
  A[Request to API host :8080] --> B{CORS preflight?}
  B -->|yes| C[Answer preflight, stop]
  B -->|no| D[Assign or propagate X-Request-Id]
  D --> E{Correlation ID middleware}
  E --> F[Enrich Serilog LogContext with CorrelationId]
  F --> G{Authenticate JWT?}
  G -->|no, public route| H[Skip auth]
  G -->|yes, protected route| I{JWT valid and role ok?}
  I -->|no| I1[401 / 403 ProblemDetails]
  I -->|yes| J[Set user claims from validated JWT]
  H --> J
  J --> K{[Non-Testing] Rate limit available?}
  K -->|no| K1[429 + Retry-After + X-RateLimit headers]
  K -->|yes| L[Route to controller]
  L --> M{Downstream result}
  M -->|2xx-4xx| N[Pass through with X-Request-Id echo]
  M -->|5xx| O[502 ProblemDetails]
```
