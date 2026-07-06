# AGENTS.md

Guidance for AI agents working in this repository.

## Project Overview

`overcut-demo-dotnet-migrator` is a deliberately legacy .NET Core 3.1 multi-project application used as a migration demo and test harness for .NET 3.1 to .NET 8 modernization work.

The repository intentionally contains patterns that are obsolete, brittle, or unsafe in modern .NET applications. Do **not** assume every pitfall is an accidental defect. Many of them are test data for migration agents and should only be changed when the task explicitly asks for migration, modernization, or remediation.

Primary sources of truth:

- `README.md` — setup, test commands, and the authoritative list of intentional migration pitfalls.
- `Prompt.md` — source prompt describing the backend migration agent and QA agent behavior.
- `overcut-out/MANIFEST.md` — generated Overcut artifact manifest, mappings, TODOs, integration notes, and import guidance.

## Repository Structure

| Path | Purpose |
| --- | --- |
| `LegacyTaskApp.Domain/` | Domain layer with entities, enums, static helper services, interfaces, and JSON-facing models. Targets `netcoreapp3.1`. |
| `LegacyTaskApp.Data/` | Data layer with EF Core context/configuration/migrations, MongoDB context, repositories, and `TaskManagerService`. References Domain. Targets `netcoreapp3.1`. |
| `LegacyTaskApp.Web/` | ASP.NET Core MVC web app with controllers, middleware, Razor views, appsettings, static assets, Identity setup, and service registration. References Domain and Data. Targets `netcoreapp3.1`. |
| `LegacyTaskApp.Tests/` | xUnit test project for domain helpers and `TaskManagerService`. Uses EF Core InMemory, Moq, and concrete service construction. Targets `netcoreapp3.1`. |
| `overcut-out/` | Generated Overcut assets: agents, skills, workflow JSON, and conversion manifest. |
| `dotnet3-migration-demo.slnx` | Solution file listing the four `LegacyTaskApp.*` projects. |
| `global.json` | Pins .NET SDK `3.1.426` with `rollForward` disabled. |
| `docker-compose.yml` | Local SQL Server 2019 and MongoDB 4.4 services for development/test data dependencies. |

Project dependency flow:

```text
LegacyTaskApp.Domain
  ↑
LegacyTaskApp.Data
  ↑
LegacyTaskApp.Web

LegacyTaskApp.Tests → LegacyTaskApp.Domain + LegacyTaskApp.Data
```

## Development Guidelines

- Work from the repository root unless a command explicitly needs a project path.
- Preserve the legacy baseline unless the task is specifically a migration or modernization task.
- When updating code, keep project references aligned with the layered architecture:
  - Domain should not depend on Data or Web.
  - Data may depend on Domain.
  - Web may depend on Domain and Data.
  - Tests may depend on Domain and Data.
- Prefer small, targeted changes. This repository is designed to expose migration pitfalls, so broad cleanup can remove important test coverage for agents.
- Do not add real secret values. Reference secret names only.
- Treat hard-coded demo connection strings in `README.md`, `appsettings.json`, and Docker configuration as intentional demo pitfalls, not production guidance.
- If performing the migration workflow described in `Prompt.md`, preserve research findings in `Knowledgebase.md` as directed there.

## Code Patterns

### Legacy hosting and web setup

- `LegacyTaskApp.Web/Program.cs` uses `Host.CreateDefaultBuilder()` and `UseStartup<Startup>()`.
- `LegacyTaskApp.Web/Startup.cs` contains service registration and middleware configuration.
- MVC globally enables Newtonsoft.Json through `AddNewtonsoftJson()`.
- `TaskManagerService` is registered as a concrete scoped service without an interface.
- `MongoDbContext` is registered as a singleton.
- `ServiceLocator.Current` is initialized from `app.ApplicationServices`.

### Domain model and helper patterns

- `LegacyTaskApp.Domain/Entities/TaskItem.cs` sits below a deep inheritance chain:

```text
BaseEntity → AuditableEntity → NamedEntity → TaskItem
```

- `LegacyTaskApp.Domain/Services/DateHelper.cs` and `LegacyTaskApp.Domain/Services/TaskValidator.cs` are static helper classes.
- `LegacyTaskApp.Domain/Models/TaskSummaryModel.cs` uses Newtonsoft.Json attributes such as `[JsonProperty]`, `[JsonIgnore]`, and `StringEnumConverter`.

### Data access patterns

- `LegacyTaskApp.Data/Context/AppDbContext.cs` inherits from `IdentityDbContext<AppUser>` and applies `TaskItemConfiguration`.
- EF Core patterns include `HasAlternateKey`, enum `HasConversion<string>()`, and unconditional sensitive-data logging when configuring an unconfigured context.
- `LegacyTaskApp.Data/Repositories/TaskRepository.cs` calls `Database.EnsureCreated()` in the constructor.
- `LegacyTaskApp.Data/Context/MongoDbContext.cs` uses MongoDB.Driver 2.x conventions, including static `BsonClassMap.RegisterClassMap<T>` registration and `Find(FilterDefinition<T>)`.

### Service and controller patterns

- `LegacyTaskApp.Data/Services/TaskManagerService.cs` is intentionally a god class that mixes task CRUD, user management, validation, notification formatting, CSV export, and dashboard statistics.
- `TaskManagerService` depends directly on `AppDbContext` and `MongoDbContext`, and it calls static domain helpers directly.
- `LegacyTaskApp.Web/Infrastructure/ServiceLocator.cs` is a static service locator used to bypass constructor injection.
- `LegacyTaskApp.Web/Middleware/RequestLoggingMiddleware.cs` uses synchronous middleware (`Invoke(HttpContext)`) and synchronously invokes the next delegate.
- `LegacyTaskApp.Web/Middleware/UserContextMiddleware.cs` injects `IHttpContextAccessor` into middleware even though `HttpContext` is available as an invocation parameter.

## Quality Standards

- Follow the existing C# style unless a task explicitly asks for a migration or refactor.
- Keep tests deterministic. Existing tests use unique EF Core InMemory database names for isolation.
- Add or update tests when changing behavior, especially in Domain services and `TaskManagerService`.
- For migration work, verify both application build behavior and tests after updating target frameworks and packages.
- Do not silently remove intentional migration pitfalls unless the requested task is to modernize or fix them.
- If changing generated Overcut assets under `overcut-out/`, keep `overcut-out/MANIFEST.md` consistent with the generated files.

## Critical Rules

1. **Do not commit, push, or create a pull request unless explicitly asked.**
2. **Do not invent project behavior.** Validate facts against the actual files in this repository.
3. **Do not treat intentional pitfalls as ordinary bugs.** They exist to test migration agents.
4. **Do not add secret values.** Use secret names only, such as `BRAVE_API_KEY` or `TAVILY_API_KEY` when discussing the research MCP from `Prompt.md` / `overcut-out/MANIFEST.md`.
5. **Respect `global.json`.** The baseline SDK is pinned to .NET SDK `3.1.426` with roll-forward disabled.
6. **Use Docker Compose only when the task requires infrastructure.** `docker-compose.yml` starts SQL Server and MongoDB for local data dependencies.
7. **Coordinate migration and QA responsibilities according to `Prompt.md`.** The backend migration role performs code changes; the QA role runs tests and reports issues without changing code.

## Common Tasks

### Start local infrastructure

```bash
docker compose up -d
```

This starts:

- SQL Server 2019 container on port `1433`.
- MongoDB 4.4 container on port `27017`.

### Restore dependencies

```bash
dotnet restore
```

### Build the solution

```bash
dotnet build
```

### Run the web app

```bash
dotnet run --project LegacyTaskApp.Web
```

The README states the app is available at `https://localhost:5001` or `http://localhost:5000`.

### Run tests

```bash
dotnet test
```

The README states zero failures are expected on a clean .NET Core 3.1 SDK installation.

### Migration workflow expectations

For .NET 3.1 to .NET 8 migration tasks, `Prompt.md` directs the backend agent to:

1. Research known .NET 3.1 to .NET 8 migration issues before changing code.
2. Save research findings to `Knowledgebase.md`.
3. Update dependencies, SDK settings, and code patterns for .NET 8.
4. Add newly discovered migration issues to `Knowledgebase.md`.
5. Delegate test execution to the QA agent rather than running tests directly, when following that prompt's workflow.

## Reference Examples

Use these files as concrete examples when making or reviewing changes:

### Domain

- `LegacyTaskApp.Domain/Services/DateHelper.cs` — static date helper methods.
- `LegacyTaskApp.Domain/Services/TaskValidator.cs` — static validation helper methods.
- `LegacyTaskApp.Domain/Entities/BaseEntity.cs`
- `LegacyTaskApp.Domain/Entities/AuditableEntity.cs`
- `LegacyTaskApp.Domain/Entities/NamedEntity.cs`
- `LegacyTaskApp.Domain/Entities/TaskItem.cs` — bottom of the entity inheritance chain.
- `LegacyTaskApp.Domain/Models/TaskSummaryModel.cs` — Newtonsoft.Json model attributes.

### Data

- `LegacyTaskApp.Data/Context/AppDbContext.cs` — EF Core and Identity context.
- `LegacyTaskApp.Data/Context/MongoDbContext.cs` — MongoDB.Driver 2.x context and audit log access.
- `LegacyTaskApp.Data/Configuration/TaskItemConfiguration.cs` — EF entity configuration.
- `LegacyTaskApp.Data/Repositories/TaskRepository.cs` — repository with `EnsureCreated()` pitfall.
- `LegacyTaskApp.Data/Services/TaskManagerService.cs` — concrete god-class service.

### Web

- `LegacyTaskApp.Web/Program.cs` — legacy `IHostBuilder` entry point.
- `LegacyTaskApp.Web/Startup.cs` — service and middleware configuration.
- `LegacyTaskApp.Web/Middleware/RequestLoggingMiddleware.cs` — synchronous middleware pitfall.
- `LegacyTaskApp.Web/Middleware/UserContextMiddleware.cs` — middleware `IHttpContextAccessor` usage.
- `LegacyTaskApp.Web/Infrastructure/ServiceLocator.cs` — static service locator.
- `LegacyTaskApp.Web/Controllers/TasksController.cs` — MVC task controller.
- `LegacyTaskApp.Web/Controllers/TaskApiController.cs` — API task controller.

### Tests

- `LegacyTaskApp.Tests/DateHelperTests.cs` — domain helper tests.
- `LegacyTaskApp.Tests/TaskValidatorTests.cs` — validation helper tests.
- `LegacyTaskApp.Tests/TaskManagerServiceTests.cs` — concrete service tests using EF Core InMemory databases with unique names.

### Generated Overcut assets

- `overcut-out/agents/dotnet-migration-engineer.agent.json` — generated migration engineer agent.
- `overcut-out/agents/dotnet-migration-qa.agent.json` — generated QA agent.
- `overcut-out/skills/dotnet3-to-dotnet8-migration-playbook/SKILL.md` — migration playbook skill.
- `overcut-out/skills/dotnet-migration-test-verification/SKILL.md` — test verification skill.
- `overcut-out/skills/migration-knowledgebase-maintenance/SKILL.md` — knowledgebase maintenance skill.
- `overcut-out/workflows/dotnet3-to-dotnet8-migration.workflow.json` — generated migration workflow.

## Additional Resources

- `README.md` — baseline developer setup, test command, and known pitfalls.
- `Prompt.md` — migration/QA agent responsibilities and research requirements.
- `overcut-out/MANIFEST.md` — conversion notes, source-to-target mappings, TODOs, MCP/secret names, and import steps.
- `LegacyTaskApp.Web/appsettings.json` — demo application configuration; hard-coded credentials here are intentional migration pitfalls.
