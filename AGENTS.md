# AGENTS

## Repository Structure

- `RPGEconomy.API`: ASP.NET Core controller-based HTTP entry point (`Program.cs`, controllers, request/exception middleware).
- `RPGEconomy.UI`: standalone Blazor WebAssembly browser client that consumes the authenticated HTTP API.
- `RPGEconomy.API.IntegrationTests`: HTTP integration tests built on `WebApplicationFactory` against the shared Postgres test database.
- `RPGEconomy.Analytics`: stateless economy advisory rules for settlement analytics.
- `RPGEconomy.Analytics.Service`: ASP.NET Core gRPC host exposing the internal economy analytics service.
- `RPGEconomy.Analytics.Tests`: unit tests for analytics recommendation rules.
- `RPGEconomy.Application`: repository/service abstractions, simulation execution contracts, DTOs, and concrete application services.
- `RPGEconomy.Application.Tests`: unit tests for application services and orchestration.
- `RPGEconomy.Domain`: domain entities, simulation job state, enums, and shared `Result` / `Result<T>`.
- `RPGEconomy.Domain.Tests`: unit tests for domain behavior and invariants.
- `RPGEconomy.Identity`: Dapper-backed ASP.NET Core Identity persistence, JWT issuance, bootstrap-user seeding, and auth database migrations.
- `RPGEconomy.Identity.Tests`: unit and integration-style tests for identity stores, seeding, and JWT login flow.
- `RPGEconomy.Infrastructure`: Dapper repositories, SQL query classes, connection factory, migrations, and simulation execution decorators.
- `RPGEconomy.Infrastructure.IntegrationTests`: repository and decorator integration tests against the shared Postgres test database.
- `RPGEconomy.Simulation`: local simulation executor, simulation context, production and market simulation services.
- `RPGEconomy.Simulation.Service`: Kafka consumer worker host that executes simulation jobs out of process.
- `RPGEconomy.Simulation.Tests`: unit tests for simulation engine and simulation services.
- `RPGEconomy.Testing`: shared testing utilities for the Postgres test database, seed data, and cross-project test coordination.
- `docs/architecture.md`: current architecture snapshot; keep it aligned with actual project boundaries and dependency flow.

## Architecture Constraints Already In Use

- Keep reference directions: `API -> Application, Identity, Infrastructure`; `Application -> Domain`; `Identity` stays isolated from the domain stack; `Infrastructure -> Application, Domain`; `Simulation -> Application, Domain`; `Simulation.Service -> Application, Infrastructure, Simulation`.
- Keep analytics stateless: `Analytics.Service -> Analytics`; the API/Application side gathers snapshots and calls analytics through an Application abstraction implemented in Infrastructure.
- Keep controllers thin: accept route/body data, call one application service, translate `Result` to HTTP responses.
- Keep the Blazor WebAssembly UI as an HTTP client of `RPGEconomy.API`; do not reference Application, Domain, Infrastructure, Identity, or Simulation projects from the UI.
- Put business orchestration in `RPGEconomy.Application` services. Expected business failures use `Result` / `Result<T>`, not exceptions.
- Keep persistence in `RPGEconomy.Infrastructure` with repository implementations plus hand-written SQL in `Persistence/Queries`; no EF Core/`DbContext`.
- Keep startup DB migration in `RPGEconomy.API` via `MigrationRunner`; SQL scripts stay embedded under `RPGEconomy.Infrastructure/Migrations/Scripts`. The simulation worker may also run the same economy migrations at startup because it is independently hostable against the shared economy database.
- Keep identity persistence inside `RPGEconomy.Identity` with Dapper, handwritten SQL, and its own DbUp migration scripts; do not introduce EF Core for auth storage.
- Keep Redis as an optional infrastructure cache for derived catalog read models only; do not use it as the source of truth for Identity, simulation job lifecycle, warehouses, markets, or domain aggregate state.
- Keep the analytics gRPC service read-only and persistence-free; do not let it read PostgreSQL, Redis, or Kafka directly.
- Keep `ISimulationExecutor` implemented in `RPGEconomy.Simulation` and decorated in infrastructure (`LoggingSimulationDecorator`, `TransactionSimulationDecorator`) for the worker host.
- Keep simulation request orchestration and job lifecycle in `RPGEconomy.Application` via `ISimulationService` and `ISimulationJobProcessor`.
- Keep Kafka as the required transport for world update simulation requests. API publishes simulation commands; `RPGEconomy.Simulation.Service` consumes them and publishes completion/failure/cancellation outcomes.
- Keep simulation idempotency durable in PostgreSQL via `simulation_jobs.idempotency_key`; do not use Redis or in-memory state for duplicate detection.

## Build / Test Commands

- `dotnet restore RPGEconomy.slnx`
- `dotnet build RPGEconomy.slnx`
- `dotnet run --project RPGEconomy.API`
- `dotnet run --project RPGEconomy.UI`
- `dotnet run --project RPGEconomy.Analytics.Service`
- `dotnet run --project RPGEconomy.Simulation.Service`
- `dotnet test RPGEconomy.slnx -m:1`
  - Recommended full-suite command.
  - `-m:1` keeps solution-level test project execution sequential, which avoids contention around the shared integration-test environment.
- `dotnet test RPGEconomy.Identity.Tests/RPGEconomy.Identity.Tests.csproj --no-build`
- `dotnet test RPGEconomy.API.IntegrationTests/RPGEconomy.API.IntegrationTests.csproj --no-build`
- `dotnet test RPGEconomy.Infrastructure.IntegrationTests/RPGEconomy.Infrastructure.IntegrationTests.csproj --no-build`
  - Recommended focused commands for integration projects after a successful build.
  - Integration tests use shared Postgres test databases and shared fixtures from `RPGEconomy.Testing`.
  - xUnit parallelization is disabled at the integration-test assembly level, and the shared database fixture acquires a global file lock before bootstrapping the database.

## Coding Rules Grounded In This Codebase

- Target framework is `net10.0` with nullable and implicit usings enabled in every project.
- Keep request models as small `record` types next to controllers; there is no separate contracts assembly.
- Validation is imperative in controllers/application services/domain methods. Do not introduce MediatR, FluentValidation, DataAnnotations pipelines, or Minimal APIs unless the repo is being intentionally reworked.
- Repositories open connections through `IDbConnectionFactory` and use Dapper async APIs. Follow the existing `Queries` + `Repositories` split.
- For aggregate-like saves, preserve the current explicit child-row replacement style where repositories already use it.
- Logging uses built-in `ILogger<T>` plus the existing middleware/decorator pattern; do not add a separate logging stack casually.
- Keep shared integration-test infrastructure in `RPGEconomy.Testing`. Do not duplicate database fixtures or shared collection names in individual integration-test projects.
- Do not call xUnit collection fixture lifecycle methods manually from tests. Let xUnit own fixture initialization and cleanup.

## Documentation / Update Expectations

- When changing project boundaries, dependency directions, persistence approach, simulation wiring, or error-handling flow, update `docs/architecture.md` in the same change.
- When changing cross-cutting architectural decisions, add or update an ADR under `docs/adr`.
- Update this file when repository structure, build/test commands, or the enforced coding conventions above stop matching the codebase.
