# LMS Web App

A CV-grade **Modular Monolith Learning Management System (LMS)** built with
**.NET 10 (`net10.0`)**, ASP.NET Core, EF Core, MediatR in-process events, and
enforced module boundaries.

> **Status:** foundation and skeleton only. The first feature slice will be
> `Auth`; see `PROJECT_OVERVIEW.md` and `lms_plan.md` for the living plan and
> progress (these two files are local-only and intentionally not tracked).

## Architecture at a glance

- **Modular monolith:** one deployable API, isolated modules under
  `src/Modules/*`, each with its own DbContext/schema and public
  `I{Module}Api` facade.
- **Shared kernel:** `src/Lms.SharedKernel` contains only domain/application
  primitives (`Entity`, `AggregateRoot`, `ValueObject`, `Result`, `IClock`,
  `ICurrentUser`) and never references a module or the API.
- **Communication:** modules talk through their public facade interfaces and,
  where appropriate, MediatR `INotification` domain/integration events. They do
  not reach into each other's DbContexts, entities, or infrastructure.
- **Clean seam for ExaminationSystem:** the unfinished CQRS exam solution is a
  reference only. No code is copied in yet; quizzes/certificates and the API
  composition root keep a clean boundary for a later integration.
- **Observability:** the final cross-cutting pass adds Serilog structured logs,
  request/correlation IDs, ProblemDetails, rate limiting, health/readiness,
  metrics, and clean documentation.

## Solution layout

| Path | Contents |
|---|---|
| `src/Lms.Api` | ASP.NET Core composition host, endpoints, middleware, health/readiness |
| `src/Lms.SharedKernel` | Domain/application primitives and shared abstractions |
| `src/Modules/Auth` | Authentication, registration, OTP, refresh/reset, JWT (next slice) |
| `src/Modules/Users` | Profiles, roles/status, user administration |
| `src/Modules/Courses` | Catalogs, courses, sections/learning items |
| `src/Modules/Media` | Uploads, storage, renditions, signed URLs |
| `src/Modules/Enrollment` | Enrollment lifecycle and access |
| `src/Modules/Payments` | Checkout, provider webhooks, refunds |
| `src/Modules/Progress` | Progress, completions, analytics inputs |
| `src/Modules/Quizzes` | Quizzes, questions, attempts, scoring |
| `src/Modules/Certificates` | Certificate issuance and verification |
| `src/Modules/Notifications` | Notifications, preferences, email/in-app delivery |
| `src/Modules/Analytics` | Aggregate reporting and dashboards |
| `tests/Lms.ArchitectureTests` | NetArchTest boundary and public-seam tests |
| `tests/Lms.SharedKernel.Tests` | Unit tests for shared primitives |

## Prerequisites

- .NET SDK 10 (this repo pins `10.0.100` with `rollForward: latestMajor`; a
  newer SDK can build `net10.0`)
- Docker + Docker Compose for local infrastructure (optional for builds/tests)

## Build and test

```bash
dotnet restore LMS_Web_App.sln
dotnet build LMS_Web_App.sln
dotnet test LMS_Web_App.sln
```

## Local development

```bash
docker compose up -d sqlserver mailhog
# run the API with the local connection string / JWT values from .env.example
dotnet run --project src/Lms.Api
```

Copy `.env.example` to `.env` for local values. Keep secrets out of source.

## Architecture rules

`tests/Lms.ArchitectureTests` enforces that modules never reference each other
or the API, that the SharedKernel has no module/API dependencies, and that each
module exposes its public `I{Module}Api` seam. These tests run in CI.

## Git workflow

- One branch per feature/module (for example `feat/auth`).
- Small Conventional Commits; no giant feature commits.
- Local merges keep feature branches clean and ready for a pull request.
- Always use the repository's existing git author configuration.

## License

MIT — see [LICENSE](LICENSE).