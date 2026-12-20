# 05 — Sequence Diagrams

## Auth: register → OTP → login → refresh rotation → reuse revocation

```mermaid
sequenceDiagram
  participant U as User
  participant API as LMS API Host
  participant Auth as Auth Module
  participant N as Notifications Module
  U->>API: POST /api/auth/register
  API->>Auth: forward (auth tier 30/min/IP)
  Auth->>Auth: create Pending identity, BCrypt-12 hash
  Auth->>Auth: role=instructor? → create application
  Auth--)N: UserRegistered + OtpRequested
  N-->>U: OTP email via SMTP
  U->>API: POST /api/auth/verify-otp
  API->>Auth: forward
  Auth->>Auth: OTP consumed, status Active
  U->>API: POST /api/auth/login
  Auth->>Auth: verify password, reset failures
  Auth-->>U: access_token + refresh_token family F
  U->>API: POST /api/auth/refresh (rt1)
  Auth->>Auth: revoke rt1, issue rt2 in family F
  Auth-->>U: new token pair
  rect rgb(255, 230, 230)
    U->>API: POST /api/auth/refresh (rt1 replayed by attacker)
    Auth->>Auth: rt1 already revoked → reuse detected
    Auth->>Auth: revoke entire family F
    Auth-->>U: 401
  end
```

## Course enrollment → payment → analytics projection

```mermaid
sequenceDiagram
  participant S as Student
  participant API as LMS API Host
  participant Enr as Enrollment Module
  participant Pay as Payments Module
  participant ST as Stripe
  participant An as Analytics Module
  S->>API: POST /api/payments/checkout {course_id}
  API->>Pay: create PaymentIntent
  Pay->>ST: PaymentIntents.create
  ST-->>Pay: pi id + client_secret
  Pay-->>API: {payment_intent_id, client_secret}
  API-->>S: 200 {client_secret}
  S->>ST: confirm card payment
  ST->>API: POST /api/payments/webhook payment_intent.succeeded
  API->>Pay: verify signature, dedupe event id
  Pay->>Pay: mark Payment Succeeded
  Pay->>Enr: PaymentSucceeded event
  Enr->>Enr: create enrollment source=purchase
  Enr-->>Pay: enrollment created
  Pay--)An: PaymentSucceeded (in-process)
  An->>An: upsert CourseMetrics (revenue, enrollments)
  Pay--)N: Notification: payment confirmation email
```

## Instructor publishes course → analytics + notifications

```mermaid
sequenceDiagram
  participant I as Instructor
  participant API as LMS API Host
  participant Crs as Courses Module
  participant An as Analytics Module
  participant N as Notifications Module
  participant Enr as Enrollment Module
  I->>API: POST /api/instructor/courses/{id}/publish
  API->>Crs: validate (≥1 section, ≥3 lessons, videos ready)
  Crs->>Crs: status=Published, published_at=now
  Crs--)An: CoursePublished event
  An->>An: upsert CourseMetrics with instructor_id
  Crs--)N: CoursePublished event
  N->>N: send course published email to subscribers
  Crs--)Enr: CoursePublished event
  Enr->>Enr: notify enrolled students of new content
  API-->>I: 200 OK
```

## Lesson completion → course completion → certificate

```mermaid
sequenceDiagram
  participant S as Student
  participant API as LMS API Host
  participant Prog as Progress Module
  participant Cert as Certificates Module
  participant N as Notifications Module
  S->>API: POST /api/lessons/{id}/complete
  API->>Prog: verify enrollment access
  Prog->>Prog: upsert LessonProgress completed=true
  Prog->>Prog: recalculate course progress percent
  rect rgb(230, 255, 230)
    alt progress < 100%
      Prog-->>API: 200 {progress_percent}
    else progress == 100%
      Prog->>Prog: publish CourseCompleted once
      Prog--)Cert: CourseCompleted event
      Cert->>Cert: issue Certificate (verification code)
      Cert->>N: CertificateIssued event
      N-->>S: certificate issued email
      Prog-->>API: 200 {progress_percent: 100, certificate_id}
    end
  end
```

## Video upload → transcoding → stream

```mermaid
sequenceDiagram
  participant I as Instructor
  participant API as LMS API Host
  participant Med as Media Module
  participant S3 as MinIO Object Storage
  participant W as Transcoding Worker
  I->>API: POST /api/instructor/lessons/{id}/video/upload-url
  API->>Med: validate file type/size
  Med->>S3: create presigned PUT URL
  API-->>I: {upload_url, object_key, expires_at}
  I->>S3: PUT video file (direct upload)
  I->>API: POST /api/instructor/lessons/{id}/video/complete
  API->>Med: verify object exists in S3
  Med->>Med: set video state=processing
  Med->>W: enqueue transcoding job
  API-->>I: 202 Accepted
  W->>W: FFmpeg → HLS renditions (360p/720p/1080p)
  W->>Med: set state=ready, publish VideoProcessed
  Med->>S3: delete raw file after retention
```

## Student quiz attempt → submit → server-clock grading → QuizSubmitted

```mermaid
sequenceDiagram
  participant S as Student
  participant API as LMS API Host
  participant QZ as Quizzes Module
  participant An as Analytics Module
  participant Prog as Progress Module
  participant N as Notifications Module
  participant Cert as Certificates Module
  S->>API: POST /api/quizzes/{id}/attempts (write tier)
  API->>QZ: StartAttemptAsync(student_id, quiz_id)
  QZ->>QZ: check max_attempts cap → 403 {attempts_used, max_attempts}
  QZ->>QZ: persist shuffled question/option order
  API-->>S: 200 StartAttemptResponse (no is_correct)
  S->>API: POST /api/quiz-attempts/{id}/submit {answers}
  API->>QZ: SubmitAttemptAsync(student_id, attempt_id, request)
  QZ->>QZ: reject double submit → 409
  QZ->>QZ: reject non-owner → 403
  QZ->>QZ: server clock vs ExpiresAt (+ grace) → timed_out
  QZ->>QZ: grade all-or-nothing or PartialCredit (multiple_choice)
  QZ->>QZ: store AttemptAnswers snapshots + result
  QZ-->>API: AttemptResultResponse per show_answers_after
  API-->>S: 200 {score, max_score, timed_out, passed}
  QZ--)An: QuizSubmitted event (shared contract)
  An->>An: upsert quiz metrics
  QZ--)Prog: passed quiz lesson → CompleteLessonAsync(idempotent)
  Prog->>Prog: recompute course progress percent
  QZ--)N: honour notification preferences
  Cert [upstream seam:] ICertificateRequiredQuizzes
  rect rgb(240, 240, 240)
    note right of QZ: ExaminationSystem swap seam: replace Quiz backing store behind the same IQuizzesApi/IQuizLessonAccess seam; host adapters unchanged.
  end
```

## Analytics: instructor overview query

```mermaid
sequenceDiagram
  participant I as Instructor
  participant API as LMS API Host
  participant AnM as Analytics Manager
  participant AnDb as AnalyticsDb (analytics schema)
  I->>API: GET /api/instructor/analytics/overview
  API->>AnM: GetInstructorOverviewAsync(instructor_id)
  AnM->>AnDb: check cache key analytics:instructor_overview:{id}
  alt cache hit
    AnDb-->>AnM: cached overview
  else cache miss
    AnM->>AnDb: CourseMetrics by instructor
    AnM->>AnDb: DailyEnrollments (last 30 days)
    AnM->>AnDb: TotalEnrollments sum
    AnM->>AnDb: TotalRevenue sum
    AnM->>AnDb: AvgRating
    AnM->>AnDb: store in cache 5 min
  end
  AnM-->>API: InstructorOverviewResponse
  API-->>I: 200 {total_students, total_courses, total_revenue, avg_rating, trend}
```
