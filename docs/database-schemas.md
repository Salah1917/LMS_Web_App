# Database Schemas — LMS Modular Monolith

Conventions: SQL Server per module; `Guid` PKs; snake_case tables/columns;
enum statuses stored as strings (`Active`, `PendingPayment`, …);
`created_at`/`updated_at` are `DateTimeOffset` UTC. Apply EF migrations per
module (`dotnet ef database update` per module DbContext).

## auth schema (`AuthDbContext`)

| Table | Columns |
|---|---|
| `user_identities` | `id` PK, `email` unique, `password_hash` (BCrypt-12), `full_name`, `role` (`customer`/`instructor`/`admin`), `status` (`Pending/Active/Suspended/Banned`), `failed_login_attempts`, `lockout_until?`, `created_at`, `updated_at`, `last_login_at?` |
| `otp_codes` | `id`, `user_id` FK, `code_hash`, `purpose`, `attempt_count`, `consumed_at?`, `expires_at` |
| `refresh_tokens` | `id`, `user_id` FK, `family_id`, `token_hash` unique, `revoked_at?`, `revoked_reason?`, `replaced_by_token_id?`, `created_by_ip?`, `expires_at` |
| `password_reset_tokens` | `id`, `user_id` FK, `token_hash` unique, `requested_by_ip?`, `used_at?`, `expires_at` |
| `login_attempts` | `id`, `user_id?`, `email`, `ip_address`, `user_agent?`, `outcome` (`success`/`failed`/`locked`), `attempted_at` |
| `instructor_applications` | `id`, `user_id` FK, `bio?`, `status` (`pending/approved/rejected`), `reason?`, `created_at`, `updated_at` |

## users schema (`UsersDbContext`)

| Table | Columns |
|---|---|
| `user_profiles` | `id` (= identity Guid), `email` unique, `full_name`, `role`, `status`, `phone?`, `avatar_url?`, `bio?`, `headline?`, `created_at`, `updated_at` |
| `user_roles` | `id`, `user_id` FK, `role`, `created_at` |
| `instructor_profiles` | `id`, `user_id` FK unique, `course_count`, `student_count`, `avg_rating`, `created_at`, `updated_at` |
| `user_audit_logs` | `id`, `user_id` (subject), `actor_id`, `action`, `details?`, `created_at` |
| `addresses` | `id`, `user_id` FK→profiles, `label`, `street`, `city`, `state`, `zip`, `country`, `is_default`, timestamps |

## courses schema (`CoursesDbContext`)

| Table | Columns |
|---|---|
| `categories` | `id`, `name`, `slug` unique, `parent_id?` self-FK, `sort_order`, timestamps |
| `courses` | `id`, `name`, `slug` unique, `subtitle?`, `description`, `price`, `category_id` FK, `instructor_id` FK, `status` (`Draft/Published/Unpublished`), `thumbnail_url?`, `avg_rating`, `review_count`, `student_count`, `total_duration_seconds`, `level?`, `language?`, `tags` (serialized list), `version` int, `deleted_at?`, timestamps |
| `sections` | `id`, `course_id` FK, `title`, `sort_order`, timestamps |
| `lessons` | `id`, `section_id` FK, `title`, `type` (`video`/`article`/`quiz`/`resource`), `duration_seconds`, `video_state` (`awaiting_upload`/`processing`/`ready`/`failed`), `video_object_key?`, `is_preview`, `sort_order`, `deleted_at?`, timestamps |
| `reviews` | `id`, `course_id` FK, `user_id` FK, `rating` (1-5), `comment?`, timestamps |

## media schema (`MediaDbContext`)

| Table | Columns |
|---|---|
| `videos` | `id`, `lesson_id` FK, `instructor_id` FK, `file_name`, `content_type`, `size_bytes`, `raw_object_key`, `state`, `duration_seconds?`, `error?`, timestamps |
| `video_renditions` | `id`, `video_id` FK, `resolution` (`360p`/`720p`/`1080p`), `url`, timestamps |
| `lesson_resources` | `id`, `lesson_id` FK, `file_name`, `content_type`, `size_bytes`, `object_key`, timestamps |
| `images` | `id`, `original_url`, `thumbnail_url?`, `medium_url?`, `alt_text?`, timestamps |
| `image_variants` | `id`, `image_id` FK, `variant` (`thumb_300`/`large_800`), `url`, timestamps |

## enrollment schema (`EnrollmentDbContext`)

| Table | Columns |
|---|---|
| `enrollments` | `id`, `user_id`, `course_id`, `source` (`free`/`purchase`/`coupon`), `status` (`active`/`revoked`), `payment_id?`, `enrolled_at`, `revoked_at?`, unique(user_id, course_id) |
| `refund_requests` | `id`, `enrollment_id` FK, `user_id`, `reason?`, `status` (`requested`/`approved`/`rejected`), `processed_at?`, timestamps |

## payments schema (`PaymentsDbContext`)

| Table | Columns |
|---|---|
| `payments` | `id`, `user_id`, `course_id`, `amount`, `currency`, `status` (`Pending`/`Succeeded`/`Failed`), `provider` (`stripe`), `payment_intent_id?` unique, `client_secret?`, `price_snapshot`, `coupon_code?`, `discount?`, `source` (`checkout`/`coupon`), timestamps + `succeeded_at?/failed_at?` |
| `refunds` | `id`, `payment_id` FK, `provider_refund_id?`, `amount`, `currency`, `reason?`, `status` (`Pending`/`Succeeded`/`Failed`), `completed_at?` |
| `stripe_webhook_events` | `id`, `stripe_event_id` unique, `event_type`, `processed_at` |
| `subscriptions` | `id`, `user_id`, `plan_id`, `stripe_subscription_id?` unique, `status` (`active`/`past_due`/`canceled`), `cancel_at_period_end`, `current_period_end?`, timestamps |
| `plans` | `id`, `name`, `price`, `currency`, `interval` (`month`/`year`), `features` (serialized list), timestamps |
| `earnings_ledger` | `id`, `instructor_id`, `course_id`, `payment_id` FK, `gross`, `platform_fee`, `instructor_share`, `status` (`pending`/`paid`), `type` (`earned`/`reversal`), timestamps |

## progress schema (`ProgressDbContext`)

| Table | Columns |
|---|---|
| `lesson_progresses` | `id`, `user_id`, `lesson_id`, `course_id`, `completed`, `completed_at?`, timestamps; unique(user_id, lesson_id) |
| `quiz_results` | `id`, `user_id`, `course_id`, `quiz_id`, `score`, `max_score`, `completed`, timestamps; unique(user_id, course_id, quiz_id) |

## quizzes schema (`QuizzesDbContext`)

Migration history lives in `quizzes.__EFMigrationsHistory`.

| Table | Columns |
|---|---|
| `quizzes` | `id`, `course_id`, `lesson_id?`, `instructor_id`, `title`, `latest_version_number`, timestamps; indexes on `course_id`, `lesson_id` |
| `quiz_versions` | `id`, `quiz_id` FK, `version_number`, `pass_percent`, `time_limit_minutes?`, `max_attempts`, `shuffle_questions`, `shuffle_options`, `show_answers_after` (`always`/`after_pass`/`never`), timestamps; unique(quiz_id, version_number) |
| `questions` | `id`, `quiz_version_id` FK, `type` (`single_choice`/`multiple_choice`/`true_false`), `text`, `points`, `sort_order`, `partial_credit`, timestamps |
| `options` | `id`, `question_id` FK, `text`, `is_correct`, `sort_order`, `created_at` |
| `quiz_attempts` | `id`, `quiz_id`, `quiz_version_id`, `user_id`, `course_id`, `lesson_id?`, `status` (`in_progress`/`submitted`), `score`, `max_score`, `score_percent`, `passed`, `pass_percent_snapshot`, `started_at`, `submitted_at?`, `expires_at?`, `timed_out`, persisted shuffled question/option order JSON |
| `attempt_answers` | `id`, `attempt_id` FK, `question_id`, selected/correct option ID JSON snapshots, `is_correct`, `points_awarded`, `points_possible`, `created_at`; unique(attempt_id, question_id) |

Editing a quiz that already has attempts clones the latest version into a new
`quiz_version`, so attempts keep their own settings and answer snapshots.

## certificates schema (`CertificatesDbContext`)

| Table | Columns |
|---|---|
| `certificates` | `id`, `user_id`, `course_id`, `student_name_snapshot`, `course_title_snapshot`, `instructor_name_snapshot`, `completion_percent`, `completed_at`, `verification_code` unique (12-char base32), `pdf_storage_key?`, `pdf_content_type?`, timestamps |

## notifications schema (`NotificationsDbContext`)

| Table | Columns |
|---|---|
| `notifications` | `id`, `user_id`, `channel` (`email`/`in_app`), `type`, `recipient_email?`, `subject`, `body`, `template?`, `metadata?`, `status` (`Pending`/`Sent`/`Failed`/`Skipped`), `retry_count`, `next_retry?`, `created_at`, `updated_at`, `sent_at?`, `read_at?` |
| `notification_preferences` | `id`, `user_id` unique, `recipient_email?`, `email_order_updates`, `email_promotions`, `sms_alerts`, `updated_at` |
| `notification_logs` | `id`, `event_id`, `notification_type`, `user_id?`, `recipient`, `subject`, `channel`, `is_promotional`, `status`, `provider_message_id?`, `error?`, `sent_at?`; unique(event_id, notification_type, recipient) |

## analytics schema (`AnalyticsDbContext`)

| Table | Columns |
|---|---|
| `daily_enrollments` | `id`, `enrollment_id`, `date_key` (yyyy-MM-dd), `course_id`, `count`, `occurred_at`, timestamps |
| `course_metrics` | `id`, `course_id`, `instructor_id`, `currency`, `total_enrollments`, `total_completions`, `total_revenue`, `total_refunds`, `avg_rating`, `rating_count`, timestamps |
| `lesson_metrics` | `id`, `lesson_id`, `course_id`, `completion_count`, `total_attempts`, timestamps |
| `rating_distributions` | `id`, `course_id`, `rating` (1-5), `count`, timestamps |
| `student_enrollments` | `id`, `user_id`, `course_id`, `enrolled_at`, timestamps |

## Redis data model

| Key pattern | Type | TTL | Owner / notes |
|---|---|---|---|
| `instructor_profile:{id}` | String (JSON) | 5 min | Users; invalidated on update/publish |
| `category_list` | String (JSON) | 10 min | Courses; invalidated on change |
| `enrollment:access:{user_id}:{course_id}` | String (`true`/`false`) | 60 s | Enrollment; invalidated on enrollment change |
| `course_list:{query_hash}` | String (JSON) | 60 s | Courses; invalidated on publish/unpublish |
