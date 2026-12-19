# 01 — Use Case Diagrams

Mermaid has no native UML use-case syntax, so actors are plain nodes and use
cases are ellipses in `flowchart` form — visually equivalent, render-safe.

## Guest / Visitor

```mermaid
flowchart LR
  Guest((Guest / Visitor))
  Student((Registered Student))
  Instructor((Instructor))
  Admin((Administrator))
  Guest --> UC1((Register))
  Guest --> UC2((Login))
  Guest --> UC3((Forgot / Reset Password))
  Guest --> UC4((Browse / Filter Courses))
  Guest --> UC5((Search / Suggestions))
  Guest --> UC6((View Course Details))
  Student --> UC2
  Student --> UC7((Verify OTP))
  Student --> UC8((Refresh Token))
  Student --> UC9((Logout / Logout All))
  Student --> UC4
  Student --> UC5
  Student --> UC6
  Student --> UC10((Enroll in Course))
  Student --> UC11((View My Learning))
  Student --> UC12((Manage Profile))
  Student --> UC13((View Order / Enrollment History))
  Student --> UC14((Request Refund))
  Student --> UC15((Watch Lesson / Stream Video))
  Student --> UC16((Mark Lesson Complete))
  Student --> UC17((Leave Course Review))
  Student --> UC18((Manage Notification Preferences))
  Student --> UC19((Download Certificate))
  Student --> UC33((Start / Resume Quiz Attempt))
  Student --> UC34((Submit Quiz Attempt))
  Student --> UC35((View My Quiz Attempt History))
  Instructor --> UC2
  Instructor --> UC8
  Instructor --> UC9
  Instructor --> UC4
  Instructor --> UC6
  Instructor --> UC12
  Instructor --> UC20((Create / Edit Course))
  Instructor --> UC21((Manage Sections & Lessons))
  Instructor --> UC22((Publish / Unpublish Course))
  Instructor --> UC23((Upload Video / Resources))
  Instructor --> UC24((View Instructor Earnings))
  Instructor --> UC25((View Course Analytics))
  Instructor --> UC36((Author Quiz & Questions))
  Instructor --> UC37((Version Quiz on Edit with Attempts))
  Instructor --> UC38((View Quiz Results))
  Admin --> UC26((List and Search Users))
  Admin --> UC27((Suspend / Reactivate / Ban User))
  Admin --> UC28((Revoke User Tokens))
  Admin --> UC29((Manage Categories))
  Admin --> UC30((Approve / Reject Instructor Applications))
  Admin --> UC31((Force-Unpublish Course))
  Admin --> UC32((View Platform Analytics))
```

Quizzes (`UC33`–`UC38`) is implemented on `feat/quizzes-retro`; the later
`ExaminationSystem` slice will reuse the same `IQuizzesApi` seam rather than
introducing a second authoring/attempt flow.

## External actors

```mermaid
flowchart LR
  Stripe((Stripe))
  SMTP((SMTP / MailKit))
  MinIO((MinIO S3))
  API((LMS API Host))
  Stripe -->|"payment_intent.succeeded webhook"| API
  Stripe -->|"payment_intent.payment_failed webhook"| API
  Stripe -->|"charge.refunded webhook"| API
  SMTP -->|"deliver transactional + promo email"| API
  MinIO -->|"store originals + renditions"| API
```
