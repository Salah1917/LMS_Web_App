# 06 — ER & State Machine Diagrams

## Entity-relationship diagrams (one per module schema)

### auth

```mermaid
erDiagram
  USER_IDENTITIES {
    uuid id PK
    string email UK
    string password_hash
    string full_name
    string role
    string status
    int failed_login_attempts
    datetime lockout_until
    datetime last_login_at
  }
  OTP_CODES {
    uuid id PK
    uuid user_id FK
    string code_hash
    string purpose
    int attempt_count
    datetime expires_at
    datetime consumed_at
  }
  REFRESH_TOKENS {
    uuid id PK
    uuid user_id FK
    uuid family_id
    string token_hash UK
    datetime revoked_at
    string revoked_reason
    uuid replaced_by_token_id
    datetime expires_at
  }
  PASSWORD_RESET_TOKENS {
    uuid id PK
    uuid user_id FK
    string token_hash UK
    datetime expires_at
    datetime used_at
  }
  LOGIN_ATTEMPTS {
    uuid id PK
    uuid user_id FK
    string email
    string ip_address
    string outcome
    datetime attempted_at
  }
  INSTRUCTOR_APPLICATIONS {
    uuid id PK
    uuid user_id FK
    string bio
    string status
    string reason
    datetime created_at
    datetime updated_at
  }
  USER_IDENTITIES ||--o{ OTP_CODES : receives
  USER_IDENTITIES ||--o{ REFRESH_TOKENS : owns
  USER_IDENTITIES ||--o{ PASSWORD_RESET_TOKENS : requests
  USER_IDENTITIES ||--o{ LOGIN_ATTEMPTS : attempts
  USER_IDENTITIES ||--o{ INSTRUCTOR_APPLICATIONS : submits
```

### users

```mermaid
erDiagram
  USER_PROFILES {
    uuid id PK
    string email UK
    string full_name
    string role
    string status
    string phone
    string avatar_url
    string bio
    string headline
  }
  USER_ROLES {
    uuid id PK
    uuid user_id FK
    string role
  }
  INSTRUCTOR_PROFILES {
    uuid id PK
    uuid user_id UK
    int course_count
    int student_count
    decimal avg_rating
  }
  USER_AUDIT_LOGS {
    uuid id PK
    uuid user_id FK
    uuid actor_id
    string action
    string details
    datetime created_at
  }
  ADDRESSES {
    uuid id PK
    uuid user_id FK
    string label
    string street
    string city
    string state
    string zip
    string country
    bool is_default
  }
  USER_PROFILES ||--o{ USER_ROLES : has
  USER_PROFILES ||--o{ INSTRUCTOR_PROFILES : profile
  USER_PROFILES ||--o{ ADDRESSES : has
  USER_PROFILES ||--o{ USER_AUDIT_LOGS : subject
```

### courses

```mermaid
erDiagram
  CATEGORIES {
    uuid id PK
    string name
    string slug UK
    uuid parent_id FK
    int sort_order
  }
  COURSES {
    uuid id PK
    string name
    string slug UK
    string subtitle
    string description
    decimal price
    uuid category_id FK
    uuid instructor_id FK
    string status
    string thumbnail_url
    decimal avg_rating
    int review_count
    int student_count
    int total_duration_seconds
    datetime deleted_at
  }
  SECTIONS {
    uuid id PK
    uuid course_id FK
    string title
    int sort_order
  }
  LESSONS {
    uuid id PK
    uuid section_id FK
    string title
    string type
    int duration_seconds
    string video_state
    string video_object_key
    bool is_preview
    int sort_order
    datetime deleted_at
  }
  REVIEWS {
    uuid id PK
    uuid course_id FK
    uuid user_id FK
    int rating
    string comment
  }
  CATEGORIES ||--o{ COURSES : contains
  CATEGORIES ||--o{ CATEGORIES : parent
  COURSES ||--o{ SECTIONS : contains
  SECTIONS ||--o{ LESSONS : contains
  COURSES ||--o{ REVIEWS : receives
```

### media

```mermaid
erDiagram
  VIDEO_ASSETS {
    uuid id PK
    uuid lesson_id FK
    uuid instructor_id FK
    string file_name
    string content_type
    bigint size_bytes
    string raw_object_key
    string state
    int duration_seconds
    string error
  }
  VIDEO_RENDITIONS {
    uuid id PK
    uuid video_id FK
    string resolution
    string url
  }
  LESSON_RESOURCES {
    uuid id PK
    uuid lesson_id FK
    string file_name
    string content_type
    bigint size_bytes
    string object_key
  }
  IMAGE_ASSETS {
    uuid id PK
    string original_url
    string thumbnail_url
    string medium_url
    string alt_text
  }
  IMAGE_VARIANTS {
    uuid id PK
    uuid image_id FK
    string variant
    string url
  }
  VIDEO_ASSETS ||--o{ VIDEO_RENDITIONS : produces
  IMAGE_ASSETS ||--o{ IMAGE_VARIANTS : produces
```

### enrollment

```mermaid
erDiagram
  ENROLLMENTS {
    uuid id PK
    uuid user_id
    uuid course_id
    string source
    string status
    uuid payment_id
    datetime enrolled_at
    datetime revoked_at
  }
  REFUND_REQUESTS {
    uuid id PK
    uuid enrollment_id FK
    uuid user_id
    string reason
    string status
    datetime processed_at
  }
  ENROLLMENTS ||--o{ REFUND_REQUESTS : generates
```

### payments

```mermaid
erDiagram
  PAYMENTS {
    uuid id PK
    uuid user_id
    uuid course_id
    decimal amount
    string currency
    string status
    string provider
    string payment_intent_id UK
    string client_secret
    decimal price_snapshot
    string coupon_code
    decimal discount
    string source
  }
  REFUNDS {
    uuid id PK
    uuid payment_id FK
    string provider_refund_id
    decimal amount
    string currency
    string status
  }
  STRIPE_WEBHOOK_EVENTS {
    uuid id PK
    string stripe_event_id UK
    string event_type
    datetime processed_at
  }
  SUBSCRIPTIONS {
    uuid id PK
    uuid user_id
    uuid plan_id
    string stripe_subscription_id UK
    string status
    bool cancel_at_period_end
    datetime current_period_end
  }
  PLANS {
    uuid id PK
    string name
    decimal price
    string currency
    string interval
  }
  EARNINGS_LEDGER {
    uuid id PK
    uuid instructor_id
    uuid course_id
    uuid payment_id FK
    decimal gross
    decimal platform_fee
    decimal instructor_share
    string status
    string type
  }
  PAYMENTS ||--o{ REFUNDS : refunds
  PAYMENTS ||--o{ EARNINGS_LEDGER : generates
```

### progress

```mermaid
erDiagram
  LESSON_PROGRESSES {
    uuid id PK
    uuid user_id
    uuid lesson_id
    uuid course_id
    bool completed
    datetime completed_at
  }
  QUIZ_RESULTS {
    uuid id PK
    uuid user_id
    uuid course_id
    uuid quiz_id
    int score
    int max_score
    bool completed
  }
```

### quizzes (`quizzes` schema)

Migration history lives in `quizzes.__EFMigrationsHistory`.

```mermaid
erDiagram
  QUIZZES {
    uuid id PK
    uuid course_id FK
    uuid lesson_id FK
    uuid instructor_id
    string title
    int latest_version_number
    datetime created_at
    datetime updated_at
  }
  QUIZ_VERSIONS {
    uuid id PK
    uuid quiz_id FK
    int version_number
    int pass_percent
    int time_limit_minutes
    int max_attempts
    bool shuffle_questions
    bool shuffle_options
    string show_answers_after
    datetime created_at
    datetime updated_at
  }
  QUESTIONS {
    uuid id PK
    uuid quiz_version_id FK
    string type
    string text
    int points
    int sort_order
    bool partial_credit
    datetime created_at
  }
  OPTIONS {
    uuid id PK
    uuid question_id FK
    string text
    bool is_correct
    int sort_order
    datetime created_at
  }
  QUIZ_ATTEMPTS {
    uuid id PK
    uuid quiz_id FK
    uuid quiz_version_id FK
    uuid user_id
    uuid course_id
    uuid lesson_id
    string status
    int score
    int max_score
    decimal score_percent
    bool passed
    int pass_percent_snapshot
    datetime started_at
    datetime submitted_at
    datetime expires_at
    bool timed_out
    text shuffled_question_order_json
    text shuffled_option_order_json
    datetime created_at
  }
  ATTEMPT_ANSWERS {
    uuid id PK
    uuid attempt_id FK
    uuid question_id
    text selected_option_ids_json
    text correct_option_ids_json
    bool is_correct
    int points_awarded
    int points_possible
    datetime created_at
  }
  QUIZZES ||--o{ QUIZ_VERSIONS : versions
  QUIZ_VERSIONS ||--o{ QUESTIONS : contains
  QUESTIONS ||--o{ OPTIONS : offers
  QUIZZES ||--o{ QUIZ_ATTEMPTS : records
  QUIZ_VERSIONS ||--o{ QUIZ_ATTEMPTS : settings snapshot
  QUIZ_ATTEMPTS ||--o{ ATTEMPT_ANSWERS : answers
```

### certificates

```mermaid
erDiagram
  CERTIFICATES {
    uuid id PK
    uuid user_id
    uuid course_id
    string student_name_snapshot
    string course_title_snapshot
    string instructor_name_snapshot
    decimal completion_percent
    datetime completed_at
    string verification_code UK
    string pdf_storage_key
    string pdf_content_type
  }
```

### notifications

```mermaid
erDiagram
  NOTIFICATIONS {
    uuid id PK
    uuid user_id
    string channel
    string type
    string recipient_email
    string subject
    string body
    string status
    int retry_count
    datetime sent_at
    datetime read_at
  }
  NOTIFICATION_PREFERENCES {
    uuid id PK
    uuid user_id UK
    string recipient_email
    bool email_order_updates
    bool email_promotions
    bool sms_alerts
  }
  NOTIFICATION_LOGS {
    uuid id PK
    string event_id
    string notification_type
    uuid user_id FK
    string recipient
    string subject
    string channel
    string status
    string provider_message_id
    string error
    datetime sent_at
  }
  NOTIFICATION_PREFERENCES ||--o{ NOTIFICATION_LOGS : gates
```

### analytics

```mermaid
erDiagram
  DAILY_ENROLLMENTS {
    uuid id PK
    uuid enrollment_id
    string date_key
    uuid course_id
    int count
  }
  COURSE_METRICS {
    uuid id PK
    uuid course_id
    uuid instructor_id
    string currency
    int total_enrollments
    int total_completions
    decimal total_revenue
    decimal total_refunds
    decimal avg_rating
    int rating_count
  }
  LESSON_METRICS {
    uuid id PK
    uuid lesson_id
    uuid course_id
    int completion_count
    int total_attempts
  }
  RATING_DISTRIBUTIONS {
    uuid id PK
    uuid course_id
    int rating
    int count
  }
  STUDENT_ENROLLMENTS {
    uuid id PK
    uuid user_id
    uuid course_id
    datetime enrolled_at
  }
```

## State machines

### User identity lifecycle

```mermaid
stateDiagram-v2
  [*] --> Pending
  Pending --> Active : OTP verified
  Active --> Suspended : admin suspend
  Active --> Banned : admin ban
  Suspended --> Active : admin reinstate
  Suspended --> Banned : admin ban
  Banned --> Active : admin reinstate
```

### Payment lifecycle

```mermaid
stateDiagram-v2
  [*] --> Pending : PaymentIntent created
  Pending --> Succeeded : payment_intent.succeeded
  Pending --> Failed : payment_intent.payment_failed
  Succeeded --> PartiallyRefunded : partial refund confirmed
  Succeeded --> Refunded : full refund confirmed
  PartiallyRefunded --> Refunded
  Failed --> [*]
  Refunded --> [*]
```

### Enrollment lifecycle

```mermaid
stateDiagram-v2
  [*] --> Active : enrollment created
  Active --> Revoked : refund / ban / lapse
  Revoked --> [*]
```

### Video processing lifecycle

```mermaid
stateDiagram-v2
  [*] --> AwaitingUpload : upload URL issued
  AwaitingUpload --> Processing : upload complete
  Processing --> Ready : transcoding succeeded
  Processing --> Failed : transcoding exhausted retries
  Ready --> [*]
  Failed --> [*]
```

### Course lifecycle

```mermaid
stateDiagram-v2
  [*] --> Draft : course created
  Draft --> Published : publish validation passed
  Published --> Unpublished : admin/unpublish
  Draft --> [*] : soft delete
  Published --> [*] : soft delete
```
