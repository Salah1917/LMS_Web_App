# 03 — UML Class Diagrams

## Auth module (`auth` schema)

```mermaid
classDiagram
  class UserIdentity {
    +Guid Id
    +string Email
    +string PasswordHash
    +string FullName
    +string Role
    +string Status
    +int FailedLoginAttempts
    +DateTimeOffset? LockoutUntil
    +DateTimeOffset? LastLoginAt
    +Register()
    +RecordFailedLogin()
    +IsLockedOut()
  }
  class OtpCode {
    +Guid Id
    +Guid UserId
    +string CodeHash
    +string Purpose
    +int AttemptCount
    +DateTimeOffset ExpiresAt
    +DateTimeOffset? ConsumedAt
  }
  class RefreshToken {
    +Guid Id
    +Guid UserId
    +Guid FamilyId
    +string TokenHash
    +DateTimeOffset? RevokedAt
    +string? RevokedReason
    +Guid? ReplacedByTokenId
    +DateTimeOffset ExpiresAt
    +IsUsable()
    +Revoke(reason)
  }
  class PasswordResetToken {
    +Guid Id
    +Guid UserId
    +string TokenHash
    +DateTimeOffset ExpiresAt
    +DateTimeOffset? UsedAt
  }
  class LoginAttempt {
    +Guid Id
    +Guid? UserId
    +string Email
    +string IpAddress
    +string Outcome
    +DateTimeOffset AttemptedAt
  }
  class InstructorApplication {
    +Guid Id
    +Guid UserId
    +string? Bio
    +string Status
    +string? Reason
    +DateTimeOffset CreatedAt
    +DateTimeOffset UpdatedAt
  }
  UserIdentity "1" --> "*" RefreshToken : owns sessions
  UserIdentity "1" --> "*" OtpCode
  UserIdentity "1" --> "*" PasswordResetToken
  UserIdentity "1" --> "*" LoginAttempt
  UserIdentity "1" --> "0..1" InstructorApplication : applies
```

## Users module (`users` schema)

```mermaid
classDiagram
  class UserProfile {
    +Guid Id
    +string Email
    +string FullName
    +string Role
    +string Status
    +string? Phone
    +string? AvatarUrl
    +string? Bio
    +string? Headline
  }
  class UserRole {
    +Guid Id
    +Guid UserId
    +string Role
  }
  class InstructorProfile {
    +Guid Id
    +Guid UserId
    +int CourseCount
    +int StudentCount
    +decimal AvgRating
  }
  class UserAuditLog {
    +Guid Id
    +Guid UserId
    +Guid ActorId
    +string Action
    +string? Details
    +DateTimeOffset CreatedAt
  }
  class Address {
    +Guid Id
    +Guid UserId
    +string Label
    +string Street
    +string City
    +string State
    +string Zip
    +string Country
    +bool IsDefault
  }
  UserProfile "1" --> "*" UserRole
  UserProfile "1" --> "*" InstructorProfile
  UserProfile "1" --> "*" Address
  UserProfile "1" --> "*" UserAuditLog
```

## Courses module (`courses` schema)

```mermaid
classDiagram
  class Category {
    +Guid Id
    +string Name
    +string Slug
    +Guid? ParentId
    +int SortOrder
  }
  class Course {
    +Guid Id
    +string Name
    +string Slug
    +string Subtitle
    +string Description
    +decimal Price
    +Guid CategoryId
    +Guid InstructorId
    +string Status
    +string? ThumbnailUrl
    +decimal AvgRating
    +int ReviewCount
    +int StudentCount
    +int TotalDurationSeconds
    +Publish()
    +SoftDelete()
  }
  class Section {
    +Guid Id
    +Guid CourseId
    +string Title
    +int SortOrder
  }
  class Lesson {
    +Guid Id
    +Guid SectionId
    +string Title
    +string Type
    +int DurationSeconds
    +string VideoState
    +string? VideoObjectKey
    +bool IsPreview
    +int SortOrder
  }
  class Review {
    +Guid Id
    +Guid CourseId
    +Guid UserId
    +int Rating
    +string? Comment
  }
  Category "1" --> "*" Course
  Category "0..1" --> "*" Category : parent
  Course "1" --> "*" Section
  Section "1" --> "*" Lesson
  Course "1" --> "*" Review
```

## Media module (`media` schema)

```mermaid
classDiagram
  class VideoAsset {
    +Guid Id
    +Guid LessonId
    +Guid InstructorId
    +string FileName
    +string ContentType
    +long SizeBytes
    +string RawObjectKey
    +string State
    +int? DurationSeconds
    +string? Error
  }
  class VideoRendition {
    +Guid Id
    +Guid VideoId
    +string Resolution
    +string Url
  }
  class LessonResource {
    +Guid Id
    +Guid LessonId
    +string FileName
    +string ContentType
    +long SizeBytes
    +string ObjectKey
  }
  class ImageAsset {
    +Guid Id
    +string OriginalUrl
    +string? ThumbnailUrl
    +string? MediumUrl
    +string? AltText
  }
  VideoAsset "1" --> "*" VideoRendition
```

## Payments module (`payments` schema)

```mermaid
classDiagram
  class Payment {
    +Guid Id
    +Guid UserId
    +Guid CourseId
    +decimal Amount
    +string Currency
    +string Status
    +string Provider
    +string? PaymentIntentId
    +string? ClientSecret
    +decimal PriceSnapshot
    +string? CouponCode
    +decimal Discount
    +string Source
    +MarkSucceeded()
    +MarkFailed(reason)
  }
  class Refund {
    +Guid Id
    +Guid PaymentId
    +string? ProviderRefundId
    +decimal Amount
    +string Currency
    +string Status
    +Complete()
  }
  class Subscription {
    +Guid Id
    +Guid UserId
    +Guid PlanId
    +string Status
    +bool CancelAtPeriodEnd
  }
  class EarningsLedger {
    +Guid Id
    +Guid InstructorId
    +Guid CourseId
    +decimal Gross
    +decimal PlatformFee
    +decimal InstructorShare
    +string Status
    +string Type
  }
  Payment "1" --> "*" Refund
  Payment "1" --> "*" EarningsLedger
```

## Progress module (`progress` schema)

```mermaid
classDiagram
  class LessonProgress {
    +Guid Id
    +Guid UserId
    +Guid LessonId
    +Guid CourseId
    +bool Completed
    +DateTimeOffset? CompletedAt
  }
  class QuizResult {
    +Guid Id
    +Guid UserId
    +Guid CourseId
    +Guid QuizId
    +int Score
    +int MaxScore
    +bool Completed
  }
```

## Quizzes module (`quizzes` schema)

```mermaid
classDiagram
  class Quiz {
    +Guid Id
    +Guid CourseId
    +Guid? LessonId
    +Guid InstructorId
    +string Title
    +int LatestVersionNumber
    +AddVersion(settings, clock)
  }
  class QuizVersion {
    +Guid Id
    +Guid QuizId
    +int VersionNumber
    +int PassPercent
    +int? TimeLimitMinutes
    +int MaxAttempts
    +bool ShuffleQuestions
    +bool ShuffleOptions
    +string ShowAnswersAfter
    +AddQuestion(...)
    +UpdateQuestion(...)
  }
  class QuizSettings {
    <<value object>>
    +int PassPercent
    +int? TimeLimitMinutes
    +int MaxAttempts
    +bool ShuffleQuestions
    +bool ShuffleOptions
    +string ShowAnswersAfter
  }
  class Question {
    +Guid Id
    +Guid QuizVersionId
    +string Type
    +string Text
    +int Points
    +int SortOrder
    +bool PartialCredit
  }
  class Option {
    +Guid Id
    +Guid QuestionId
    +string Text
    +bool IsCorrect
    +int SortOrder
  }
  class QuizAttempt {
    +Guid Id
    +Guid QuizId
    +Guid QuizVersionId
    +Guid UserId
    +Guid CourseId
    +Guid? LessonId
    +string Status
    +int Score
    +int MaxScore
    +decimal ScorePercent
    +bool Passed
    +int PassPercentSnapshot
    +DateTimeOffset StartedAt
    +DateTimeOffset? SubmittedAt
    +DateTimeOffset? ExpiresAt
    +bool TimedOut
    +string ShuffledQuestionOrderJson
    +string ShuffledOptionOrderJson
    +Start(...)
    +Submit(...)
  }
  class AttemptAnswer {
    +Guid Id
    +Guid AttemptId
    +Guid QuestionId
    +string SelectedOptionIdsJson
    +string CorrectOptionIdsJson
    +bool IsCorrect
    +int PointsAwarded
    +int PointsPossible
  }
  class IQuizzesApi {
    <<interface>>
    +CreateQuizAsync(...)
    +StartAttemptAsync(...)
    +SubmitAttemptAsync(...)
    +EnsureRequiredQuizzesPassedAsync(...)
  }
  Quiz "1" --> "*" QuizVersion : versions
  QuizVersion "1" --> "*" Question : contains
  Question "1" --> "*" Option : offers
  Quiz "1" --> "*" QuizAttempt : has
  QuizVersion "1" --> "*" QuizAttempt : settings snapshot
  QuizAttempt "1" --> "*" AttemptAnswer : records
  QuizVersion --> QuizSettings : snapshots
  IQuizzesApi ..> Quiz : manages
```

## Certificates module (`certificates` schema)

```mermaid
classDiagram
  class Certificate {
    +Guid Id
    +Guid UserId
    +Guid CourseId
    +string StudentNameSnapshot
    +string CourseTitleSnapshot
    +string InstructorNameSnapshot
    +decimal CompletionPercent
    +DateTimeOffset CompletedAt
    +string VerificationCode
    +string? PdfStorageKey
    +string? PdfContentType
  }
```

## Notifications module (`notifications` schema)

```mermaid
classDiagram
  class Notification {
    +Guid Id
    +Guid UserId
    +string Channel
    +string Type
    +string RecipientEmail
    +string Subject
    +string Body
    +string Status
    +int RetryCount
    +DateTimeOffset? SentAt
    +DateTimeOffset? ReadAt
  }
  class NotificationPreference {
    +Guid Id
    +Guid UserId
    +bool EmailOrderUpdates
    +bool EmailPromotions
    +bool SmsAlerts
  }
  class NotificationLog {
    +Guid Id
    +string EventId
    +string NotificationType
    +string Recipient
    +string Status
    +string? Error
  }
  NotificationPreference --> NotificationLog : gates
```

## Analytics module (`analytics` schema)

```mermaid
classDiagram
  class DailyEnrollment {
    +Guid Id
    +Guid EnrollmentId
    +string DateKey
    +Guid CourseId
    +int Count
  }
  class CourseMetrics {
    +Guid Id
    +Guid CourseId
    +Guid InstructorId
    +string Currency
    +int TotalEnrollments
    +int TotalCompletions
    +decimal TotalRevenue
    +decimal TotalRefunds
    +decimal AvgRating
    +int RatingCount
  }
  class LessonMetrics {
    +Guid Id
    +Guid LessonId
    +Guid CourseId
    +int CompletionCount
    +int TotalAttempts
  }
  class RatingDistribution {
    +Guid Id
    +Guid CourseId
    +int Rating
    +int Count
  }
  class StudentEnrollment {
    +Guid Id
    +Guid UserId
    +Guid CourseId
    +DateTimeOffset EnrolledAt
  }
```

## Shared building blocks

```mermaid
classDiagram
  class DomainEvent {
    <<abstract>>
    +Guid Id
    +DateTimeOffset OccurredAt
  }
  class AggregateRoot {
    <<abstract>>
    +Guid Id
    +List<DomainEvent> DomainEvents
  }
  class ResultT {
    <<generic>>
    +bool IsSuccess
    +Error Error
    +T Value
  }
  class ICorrelationContext {
    +string? CorrelationId
    +SetCorrelationId(id)
    +Clear()
  }
  class CorrelationIdMiddleware {
    +InvokeAsync(context, next)
  }
  class IModuleApi {
    <<interface>>
  }
  DomainEvent <|-- CoursePublished
  DomainEvent <|-- CourseEnrolled
  DomainEvent <|-- LessonCompleted
  DomainEvent <|-- CourseCompleted
  DomainEvent <|-- PaymentSucceeded
  DomainEvent <|-- PaymentRefunded
  DomainEvent <|-- CertificateIssued
  DomainEvent <|-- VideoProcessed
  class QuizSubmitted {
    <<event>>
    +Guid SubmissionId
    +Guid UserId
    +Guid CourseId
    +Guid? LessonId
    +Guid? QuizId
    +int Score
    +int MaxScore
    +DateTimeOffset CompletedAt
  }
  DomainEvent <|-- QuizSubmitted
```
