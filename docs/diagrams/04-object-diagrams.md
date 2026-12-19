# 04 — UML Object Diagrams

Concrete runtime snapshots (values illustrative, shapes exact).

## 1. Active course enrollment with pending payment

```mermaid
flowchart LR
  subgraph PaymentsDb
    P["Payment pay_41… status=Pending<br/>amount=199.00 currency=USD<br/>course_id=crs_77… payment_intent_id=pi_3P…<br/>source=checkout price_snapshot=199.00"]
    PI["PaymentIntent pi_3P… client_secret=pi_3P…_secret_…"]
    P -->|"intent"| PI
  end
  subgraph EnrollmentDb
    E["Enrollment: not yet created<br/>awaiting payment_intent.succeeded"]
  end
  subgraph CoursesDb
    C["Course crs_77… title='ASP.NET Core Masterclass'<br/>status=Published price=199.00 instructor_id=inst_99…"]
  end
  C -.->|"course_id"| P
```

## 2. Published course with enrollments and progress

```mermaid
flowchart LR
  subgraph CoursesDb
    C["Course crs_77… status=Published<br/>student_count=42 avg_rating=4.5 review_count=128"]
    R1["Review r1: user=usr_1 rating=5"]
    R2["Review r2: user=usr_2 rating=4"]
    C --> R1
    C --> R2
  end
  subgraph EnrollmentDb
    E1["Enrollment e1: usr_1 → crs_77 source=purchase status=active"]
    E2["Enrollment e2: usr_2 → crs_77 source=free status=active"]
    E3["Enrollment e3: usr_3 → crs_77 source=purchase status=revoked"]
  end
  subgraph ProgressDb
    LP1["LessonProgress usr_1→lesson_a completed=true"]
    LP2["LessonProgress usr_1→lesson_b completed=true"]
    LP3["LessonProgress usr_2→lesson_a completed=false"]
  end
  C -.->|"enrollments"| E1
  C -.->|"enrollments"| E2
  E1 -.->|"progress"| LP1
  E2 -.->|"progress"| LP3
```

## 3. Certificate issuance snapshot

```mermaid
flowchart LR
  subgraph ProgressDb
    CP["CourseProgress: usr_5 → crs_77<br/>progress_percent=100 completed_at=T1"]
  end
  subgraph CertificatesDb
    CE["Certificate cert_88… user=usr_5 course=crs_77<br/>verification_code=AB3XK92PQR1<br/>status=issued pdf_storage_key=certs/cert_88.pdf"]
  end
  CP -->|"100% triggers"| CE
```

## 4. Analytics read-model snapshot

```mermaid
flowchart LR
  subgraph AnalyticsDb
    CM["CourseMetrics crs_77 instructor=inst_99<br/>total_enrollments=42 total_completions=35<br/>total_revenue=8358.00 avg_rating=4.5"]
    DE1["DailyEnrollment 2026-12-17 crs_77 count=3"]
    DE2["DailyEnrollment 2026-12-18 crs_77 count=5"]
    RD1["RatingDistribution crs_77 rating=5 count=80"]
    RD2["RatingDistribution crs_77 rating=4 count=35"]
    RD3["RatingDistribution crs_77 rating=3 count=10"]
    CM --> DE1
    CM --> DE2
    CM --> RD1
    CM --> RD2
    CM --> RD3
  end

## 5. Quiz attempt and result snapshot

```mermaid
flowchart LR
  subgraph QuizzesDb
    Q["Quiz qz_1 course=crs_77 lesson=les_1<br/>instructor=inst_99 latest_version_number=2"]
    V1["QuizVersion v1 pass_percent=50 max_attempts=2<br/>shuffle_questions=true show_answers_after=after_pass"]
    V2["QuizVersion v2 created after first attempt<br/>settings snapshot copied from v1"]
    QU["Question q1 type=multiple_choice points=4<br/>partial_credit=true"]
    O1["Option a is_correct=true"]
    O2["Option b is_correct=true"]
    O3["Option c is_correct=false"]
    AT["QuizAttempt at_1 user=usr_1 version=v1<br/>status=submitted score=2 max_score=4 passed=true<br/>timed_out=false submitted_at=T2"]
    AA["AttemptAnswer q1 selected=[a,c] correct=[a,b]<br/>is_correct=false points_awarded=2 points_possible=4"]
    Q --> V1
    V1 -->|"new version on edit"| V2
    V1 --> QU
    QU --> O1
    QU --> O2
    QU --> O3
    V1 --> AT
    AT --> AA
  end
  subgraph ProgressDb
    QR["QuizResult usr_1 → crs_77 quiz=qz_1<br/>score=2 max_score=4 completed=true"]
    LP["LessonProgress usr_1 → les_1 completed=true"]
    QR --> LP
  end
  AT -.->|"QuizSubmitted"| QR
```