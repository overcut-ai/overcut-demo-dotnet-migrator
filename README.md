# LegacyTaskApp — .NET 8 Migration Demo

A deliberately crafted legacy multi-project application that has been migrated from .NET Core 3.1 to .NET 8. It serves as a test harness for AI-driven migration agents and for validating common .NET 3.1 → .NET 8 upgrade pitfalls.

---

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/8.0) compatible with `global.json`
- [Docker](https://docs.docker.com/get-docker/)
- [Docker Compose](https://docs.docker.com/compose/install/)

---

## Getting Started

**1. Start the databases**

```bash
docker compose up -d
```

**2. Restore NuGet packages**

```bash
dotnet restore dotnet3-migration-demo.sln
```

**3. Build the solution**

```bash
dotnet build dotnet3-migration-demo.sln
```

**4. Run the web application**

```bash
dotnet run --project LegacyTaskApp.Web
```

The app will be available at the URLs printed by `dotnet run`.

---

## Migration Notes

The repository now targets `net8.0` across the domain, data, web, and test projects. The web app uses the .NET 8 minimal hosting model in `Program.cs`, while preserving MVC, Razor Pages, ASP.NET Core Identity, and Newtonsoft.Json formatting behavior.

The repository uses the standard `dotnet3-migration-demo.sln` solution file for .NET SDK tooling. The prior `.slnx` file was removed because this environment's .NET 8 SDK could not reliably process the repository's XML `.slnx` format.

Local SQL Server and MongoDB dependencies are still provided by `docker-compose.yml`. The local SQL Server connection string includes development-only trust/encryption settings suitable for the included Docker SQL Server instance.

---

## Known Pitfalls Preserved or Addressed

The following patterns were intentionally embedded in the original codebase and are documented in `Knowledgebase.md`:

1. **Startup.cs / IHostBuilder pattern** — migrated to .NET 8 minimal hosting in `Program.cs`.
2. **Newtonsoft.Json global formatter** — deliberately preserved with `Microsoft.AspNetCore.Mvc.NewtonsoftJson` 8.x so existing Newtonsoft attributes keep working.
3. **Synchronous middleware** — migrated to async `InvokeAsync` middleware.
4. **EF Core 3.x patterns** — EF packages upgraded to 8.x; repository constructor schema creation side effects removed; enum conversion kept explicit.
5. **MongoDB.Driver 2.x** — upgraded to a .NET 8-compatible 2.x driver and made BSON class-map registration idempotent/thread-safe.
6. **Service Locator / static helpers / god class / inheritance depth** — still intentionally present as architectural migration-test fixtures unless directly required for .NET 8 compatibility.
7. **Hard-coded local development secrets** — still present as local Docker defaults; do not use these values in production.

---

## Running Tests

The migration workflow delegates test execution to QA. When validating locally, run tests only after starting the data layer as required by the workflow:

```bash
docker compose up -d
dotnet test dotnet3-migration-demo.sln
```
