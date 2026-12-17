# Ordinal

A REST API for kanban boards. Built as a backend engineering portfolio project, not as a feature-count exercise.

The domain is deliberately boring: boards, columns, cards. What a board actually demands from a backend is not boring at all — stable ordering, concurrent edits, access control, and errors a client can act on. That is what this repository is about.

![Ordinal](docs/images/banner.png)

<p align="center">
  <img src="https://github.com/hhhasten/ordinal/actions/workflows/ci.yml/badge.svg" alt="CI" />
  <img src="https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet" alt=".NET 10" />
  <img src="https://img.shields.io/badge/PostgreSQL-16-4169E1?logo=postgresql" alt="PostgreSQL 16" />
</p>

## Table of contents

- [What works today](#what-works-today)
- [Screenshots](#screenshots)
- [Stack](#stack)
- [Repository layout](#repository-layout)
- [Running the API](#running-the-api)
- [Configuration](#configuration)
- [API](#api)
- [Testing and CI](#testing-and-ci)
- [Design notes](#design-notes)
- [Roadmap](#roadmap)
- [License](#license)

## What works today

- Email and username registration with BCrypt password hashing.
- JWT authentication, tokens issued on login and validated on every protected endpoint.
- Case-insensitive uniqueness for email and username, backed by PostgreSQL `citext` and unique indexes.
- Boards and issues scoped to the owning user; access to somebody else's data returns `404` instead of leaking its existence.
- Explicit ordering of issues within a board, with a dedicated endpoint to move an issue to another column or position.
- Consistent error responses in `application/problem+json` format.
- Health endpoint that verifies database connectivity.
- OpenAPI document and Scalar UI, exposed only when configuration enables them.

## Screenshots

Interactive API reference (Scalar), available when `ApiDocs:Enabled` is set:

![Scalar overview](docs/images/scalar.png)

Endpoint details, including request body and response codes:

![Scalar endpoint](docs/images/scalar-endpoint.png)

## Stack

| Layer | Technology |
|---|---|
| Runtime | .NET 10, ASP.NET Core |
| Data access | Entity Framework Core 10, Npgsql |
| Database | PostgreSQL 16 |
| Auth | JWT bearer tokens, BCrypt |
| API docs | Microsoft OpenAPI, Scalar |
| Logging | Serilog (console and rolling files) |
| Tests | xUnit, EF Core InMemory, Moq |
| CI | GitHub Actions with a PostgreSQL service container |

## Repository layout

```
Backend/
  Ordinal.Api/            ASP.NET Core Web API
    Configuration/        Typed, validated settings
    Controllers/          HTTP layer only
    Services/             Business logic
    Data/                 EF Core DbContext and model configuration
    Middlewares/          Global exception handling to ProblemDetails
    Migrations/           EF Core migrations
  Ordinal.Tests/          Unit tests
  compose.yaml            API + PostgreSQL for local runs
Frontend/                 Temporary demo client (Vite, React, TypeScript)
scripts/smoke.sh          End-to-end HTTP check used by CI
.github/workflows/ci.yml  Build, format check, tests, migrations, smoke test
```

The backend follows a plain layered flow: controller receives the request and delegates, service owns the rules, `AppDbContext` owns persistence. No repository-on-top-of-EF abstraction, because EF Core already is that abstraction.

## Running the API

### With Docker

Requires Docker with Compose.

```bash
cd Backend
docker compose up --build
```

- API: <http://localhost:5000>
- Scalar UI: <http://localhost:5000/scalar>
- Health: <http://localhost:5000/health>
- PostgreSQL: `localhost:5432`, database `ordinal_db`

Migrations are applied on startup, so no manual database preparation is needed. The JWT secret in `compose.yaml` is a placeholder meant for local development only.

### Locally

Requires the .NET 10 SDK and a running PostgreSQL 16 instance.

```bash
psql -U postgres -c "CREATE DATABASE ordinal_db;"
```

Secrets are not stored in the repository. Set them once per machine:

```bash
cd Backend/Ordinal.Api

dotnet user-secrets set "ConnectionStrings:Default-PostgreSQL" \
  "Host=localhost;Port=5432;Database=ordinal_db;Username=postgres;Password=your_password"

dotnet user-secrets set "JwtSettings:SecretKey" "<at least 32 random characters>"

dotnet run
```

The application validates its configuration before opening a database connection, so a missing or too short secret fails immediately with a readable message instead of an exception on the first login attempt.

## Configuration

Every setting can be supplied through `appsettings.json`, user secrets, or environment variables. Environment variables use `__` as the section separator.

| Key | Required | Default | Purpose |
|---|---|---|---|
| `ConnectionStrings:Default-PostgreSQL` | yes | — | Npgsql connection string |
| `JwtSettings:SecretKey` | yes | — | HMAC-SHA256 signing key, at least 32 characters |
| `JwtSettings:Issuer` | yes | `OrdinalApi` | Token issuer |
| `JwtSettings:Audience` | yes | `OrdinalClient` | Token audience |
| `JwtSettings:ExpiryMinutes` | no | `60` | Access token lifetime |
| `Cors:AllowedOrigins:N` | no | `http://localhost:5173` | Allowed browser origins |
| `ApiDocs:Enabled` | no | `false` | Exposes `/openapi` and `/scalar` |

`ApiDocs` is disabled by default and enabled only in `appsettings.Development.json`. A public demo deployment opts in explicitly with `ApiDocs__Enabled=true`.

## API

All endpoints except authentication and health require a bearer token.

| Method | Route | Description |
|---|---|---|
| `POST` | `/api/auth/register` | Create an account |
| `POST` | `/api/auth/login` | Obtain a JWT |
| `GET` | `/api/boards` | List boards of the current user with their issues |
| `POST` | `/api/boards` | Create a board |
| `GET` | `/api/boards/{id}` | Get a single board |
| `PUT` | `/api/boards/{id}` | Update a board |
| `DELETE` | `/api/boards/{id}` | Delete a board and its issues |
| `GET` | `/api/boards/{boardId}/issues` | List issues of a board |
| `POST` | `/api/issues` | Create an issue |
| `GET` | `/api/issues/{id}` | Get a single issue |
| `PUT` | `/api/issues/{id}` | Update title and description |
| `PATCH` | `/api/issues/{id}/status` | Move an issue to another column or position |
| `DELETE` | `/api/issues/{id}` | Delete an issue |
| `GET` | `/health` | Database connectivity check |

Status changes are deliberately separated from content updates: `PUT` cannot silently reset a card to the first column.

With `ApiDocs:Enabled=true`, the OpenAPI document is served at `/openapi/v1.json` and the interactive client at `/scalar`.

## Testing and CI

```bash
dotnet test Backend/Ordinal.slnx
```

The test suite currently covers service-level behaviour against EF Core InMemory. Broader coverage, including integration tests against a real PostgreSQL instance, is the next item on the roadmap.

CI runs on every pull request and on `main`:

1. Restore, build with `-warnaserror`, and verify formatting against `.editorconfig`.
2. Run the unit tests.
3. Start a PostgreSQL 16 service container and apply all migrations to an empty database.
4. Run `scripts/smoke.sh` against the running API: register, log in with a differently cased email, duplicate registration returning `409`, create a board, create an issue, move it, reject an unauthenticated request, and verify CORS headers.
5. Build the demo frontend.

The smoke test exists because unit tests cannot catch wiring problems. It has already caught one: validation attributes placed on record properties instead of constructor parameters, which compiled, passed tests, and returned `500` on the first real request.

## Design notes

**Case-insensitive identity.** Email and username use PostgreSQL `citext` with unique indexes. The application also checks for duplicates before inserting, but the unique index is the actual guarantee: two simultaneous registrations cannot both succeed. Unique violations are mapped to `409 Conflict` instead of surfacing as `500`.

**Configuration fails at startup.** JWT settings are bound to a typed object with data annotations and validated by `ValidateOnStart`, before migrations run. A misconfigured deployment stops immediately with a clear message.

**Errors are part of the contract.** Every failure returns `application/problem+json` with a stable status code, a human-readable detail, and a trace identifier. Expected client errors such as `404` and `409` are logged at information level; only unexpected failures are logged as errors with a stack trace.

**Ordering is explicit.** Each issue stores a numeric position within its board, and moves are a separate operation. The current implementation accepts the target position from the client, which is good enough for a single writer and is the first thing the roadmap replaces.

## Roadmap

Ordered by value, not by effort:

1. **Workspaces and membership.** Boards currently belong to one user. Roles (owner, editor, viewer) turn authorization from an ownership check into a real policy.
2. **Ordering and concurrency.** Server-side positioning (`beforeId`/`afterId`), fractional indexing to avoid renumbering, and optimistic concurrency with row versions so two people dragging the same card cannot silently overwrite each other.
3. **Test suite expansion.** Cover services, access rules, and the move logic, then add integration tests against a real PostgreSQL instance.
4. **Demo frontend rewrite.** The current client is a temporary scaffold; it will be replaced with a small, honest client that talks only to the API.
5. **Public deployment.** A live instance with seeded demo data, which would also make every link in this README clickable.

## Author

[hhhasten](https://github.com/hhhasten)

## License

MIT. See [LICENSE](LICENSE).
