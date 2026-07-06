# .NET Core 3.1 to .NET 8 Migration Knowledgebase

This knowledge base was prepared before migration work for this repository. It consolidates known issues from Microsoft migration guidance and breaking-change documentation, plus community-reported pitfalls commonly encountered when jumping from .NET Core 3.1 to .NET 8. Each entry is written in a migration-ready format: symptom, cause, and fix.

Repository context observed during research:

- Current SDK is pinned to `3.1.426` in `global.json` with `rollForward: disable`.
- Projects target `netcoreapp3.1`.
- Web stack uses ASP.NET Core MVC/Razor Pages, Identity UI, `Startup.cs`, and Newtonsoft.Json.
- Data stack uses EF Core 3.1 SQL Server, EF Core InMemory tests, and MongoDB.Driver 2.11.
- Local data layer is simulated with SQL Server 2019 and MongoDB 4.4 in `docker-compose.yml`.

## Sources consulted conceptually

- Microsoft .NET upgrade guidance for .NET Core / ASP.NET Core applications.
- Microsoft compatibility and breaking-change documentation for .NET 5, 6, 7, and 8.
- ASP.NET Core migration guidance for the minimal hosting model, endpoint routing, middleware, Identity, and serialization.
- EF Core breaking changes and provider documentation across EF Core 5 through EF Core 8.
- MongoDB .NET/C# driver upgrade notes for 2.x to newer supported driver versions.
- Community-reported migration issues from common .NET 3.1 to .NET 6/7/8 upgrades.

---

## Pitfall 1: .NET Core 3.1 SDK is end-of-life and unavailable on modern agents

**Symptom:** `dotnet restore` or `dotnet build` fails with an SDK resolution error such as `A compatible installed .NET SDK for global.json version [3.1.426] was not found`, or the build uses an unexpected SDK.

**Cause:** The repository pins SDK `3.1.426` in `global.json` with `rollForward: disable`. Modern build images usually include .NET 8 but not the end-of-life .NET Core 3.1 SDK.

**Fix:** For the migration branch, update `global.json` to a .NET 8 SDK version available on the agent, or remove strict pinning and use a roll-forward policy compatible with CI. If a pre-migration baseline build is required, install the .NET Core 3.1 SDK explicitly in the environment before changing the pin.

---

## Pitfall 2: `netcoreapp3.1` target frameworks block .NET 8 package upgrades

**Symptom:** Restore fails with package compatibility errors after upgrading packages, or code compiles against old APIs even though newer packages were expected.

**Cause:** Projects still target `netcoreapp3.1`. Current ASP.NET Core, EF Core, Identity, and test infrastructure packages expect `net8.0` or modern target frameworks.

**Fix:** Update every project target framework from `netcoreapp3.1` to `net8.0`. Keep all project references aligned so the web, data, domain, and test projects compile against the same target.

---

## Pitfall 3: Legacy `Startup.cs` / `IHostBuilder` hosting model needs careful migration

**Symptom:** After converting to .NET 8, application startup code is split between old `Program.cs` and `Startup.cs`, middleware order changes, endpoints are missing, or DI registrations are skipped.

**Cause:** ASP.NET Core 3.1 commonly uses `Host.CreateDefaultBuilder(args)` and `webBuilder.UseStartup<Startup>()`. .NET 6+ templates use the minimal hosting model with `WebApplication.CreateBuilder(args)` and a single `Program.cs`. The old pattern still has compatibility in some cases, but migration best practice is to consolidate startup logic.

**Fix:** Move `ConfigureServices` registrations into `builder.Services` and the `Configure` middleware pipeline into the `WebApplication` pipeline. Preserve middleware order: exception handling/HSTS, HTTPS/static files, routing, authentication, authorization, custom middleware, and endpoint mapping. Convert `UseEndpoints` mappings to `MapControllerRoute`, `MapRazorPages`, and other endpoint methods.

---

## Pitfall 4: Middleware with `void Invoke(HttpContext)` or synchronous next invocation breaks

**Symptom:** Runtime errors occur when the request pipeline reaches custom middleware, often involving invalid middleware signature, unawaited request delegates, response-started exceptions, or blocked synchronous I/O.

**Cause:** ASP.NET Core middleware in modern versions expects `Invoke` or `InvokeAsync` returning `Task`. A synchronous `void Invoke(HttpContext)` that calls `_next(context)` without awaiting is not safe and can fail or behave incorrectly.

**Fix:** Change middleware entry points to `public async Task InvokeAsync(HttpContext context)` and `await _next(context)`. Use asynchronous request/response body APIs. Avoid enabling `AllowSynchronousIO` as a workaround unless required for a short-lived compatibility bridge.

---

## Pitfall 5: Header mutation using `Headers.Add` can throw in modern ASP.NET Core

**Symptom:** Middleware throws `ArgumentException` or `InvalidOperationException` when adding a response header, especially if the key already exists or the response has started.

**Cause:** Older code often calls `context.Response.Headers.Add(...)`. Modern guidance prefers indexer assignment or append helpers, and header changes must happen before the response starts.

**Fix:** Set headers before awaiting downstream middleware where appropriate, using `context.Response.Headers["Header-Name"] = value` or `Append`. For headers that depend on the final response, use `context.Response.OnStarting(...)`.

---

## Pitfall 6: Newtonsoft.Json global MVC formatter can silently change serialization behavior

**Symptom:** JSON payload property names, ignored properties, enum formatting, date formatting, reference handling, or null/default handling changes after migration.

**Cause:** ASP.NET Core defaults to `System.Text.Json`, but this repository uses `Microsoft.AspNetCore.Mvc.NewtonsoftJson` and Newtonsoft attributes such as `[JsonProperty]`, `[JsonIgnore]`, and `StringEnumConverter`. Removing `AddNewtonsoftJson()` without replacing attributes changes API contracts.

**Fix:** Choose deliberately. Either keep `Microsoft.AspNetCore.Mvc.NewtonsoftJson` on a .NET 8-compatible version and keep `AddNewtonsoftJson()`, or migrate all attributes and converters to `System.Text.Json` equivalents such as `[JsonPropertyName]`, `[JsonIgnore]`, and `JsonStringEnumConverter`. Verify API responses with contract-focused tests.

---

## Pitfall 7: Direct `JsonConvert.SerializeObject` bypasses MVC formatter settings

**Symptom:** Some endpoints return JSON with different casing, converters, date formatting, or ignored properties than other controller actions.

**Cause:** Manual calls to `JsonConvert.SerializeObject` and `Content(json, "application/json")` bypass ASP.NET Core output formatters. This can mask or conflict with formatter migration decisions.

**Fix:** Prefer returning objects with `Ok(model)` / `ActionResult<T>` and let MVC format the response. If manual serialization must remain, keep the same serializer package and settings intentionally and document why.

---

## Pitfall 8: `[ApiController]` automatic validation changes expected error behavior

**Symptom:** Controller actions no longer reach manual `ModelState.IsValid` checks, or validation errors are returned as automatic 400 ProblemDetails responses.

**Cause:** `[ApiController]` automatically performs model validation before action execution. This behavior exists in ASP.NET Core 3.1 but becomes more visible during refactors to modern controller patterns.

**Fix:** Remove redundant manual validation where automatic validation is desired, or configure `ApiBehaviorOptions.SuppressModelStateInvalidFilter` only if preserving legacy manual behavior is required. Update tests to assert the intended response shape.

---

## Pitfall 9: ASP.NET Core Identity package versions must be upgraded as a set

**Symptom:** Restore/build errors around Identity types, EF stores, UI package references, Razor class libraries, or mismatched assembly versions.

**Cause:** Identity UI, Identity EntityFrameworkCore, EF Core, and ASP.NET Core shared framework versions must align. Mixing 3.1-era Identity packages with `net8.0` and EF Core 8 causes compatibility issues.

**Fix:** Upgrade Identity-related package references to .NET 8-compatible versions or remove references that are provided by `Microsoft.AspNetCore.App` when applicable. Keep EF Core provider and Identity EF store versions aligned at 8.x.

---

## Pitfall 10: EF Core 3.1 to EF Core 8 query translation can change

**Symptom:** LINQ queries that previously worked now throw translation exceptions, produce different SQL, or move work client-side differently.

**Cause:** EF Core introduced many query pipeline changes from 5 through 8. Some expressions that were translated, partially evaluated, or tolerated in 3.1 may be rejected or translated differently in 8.

**Fix:** Compile and review all failing queries. Keep query expressions server-translatable, move unsupported logic after explicit materialization, and prefer async methods such as `ToListAsync`, `FirstOrDefaultAsync`, and `SaveChangesAsync` in application code.

---

## Pitfall 11: EF Core enum string conversions may affect column sizes and comparisons

**Symptom:** Migrations produce unexpected schema changes for enum columns, string enum values fail to parse, or queries compare enum values differently.

**Cause:** `HasConversion<string>()` stores enum values as strings. Across EF Core versions, conventions and generated model metadata can differ, and existing database data must exactly match enum member names.

**Fix:** Keep the conversion explicit if string storage is part of the contract. Set max length if needed, verify existing database values, and review generated migrations before applying them.

---

## Pitfall 12: `HasAlternateKey` is not a substitute for a unique index

**Symptom:** EF model validation or migrations produce unexpected alternate-key constraints, or updates fail because EF treats a property as an alternate identity key.

**Cause:** `HasAlternateKey` makes the property part of EF's key model. Many legacy codebases used it when they only needed a database uniqueness constraint.

**Fix:** If the property is not a true domain identity, replace `HasAlternateKey` with `HasIndex(...).IsUnique()`. If it is a true alternate key, keep it and verify relationship mappings and migrations.

---

## Pitfall 13: `EnsureCreated()` conflicts with migrations and production schema management

**Symptom:** Database schema is created without migrations history, later migrations fail, or repository construction has side effects and slow startup.

**Cause:** Calling `_context.Database.EnsureCreated()` in a repository constructor bypasses EF migrations and mixes schema management into runtime data access.

**Fix:** Remove `EnsureCreated()` from constructors. Use migrations (`Database.Migrate()` in a controlled startup path or deployment pipeline) for relational databases. Keep `EnsureCreated()` only for isolated test databases where migrations are intentionally not used.

---

## Pitfall 14: EF Core design-time DbContext factory may break after package and configuration changes

**Symptom:** `dotnet ef migrations add` or `dotnet ef database update` fails because the design-time context cannot be created, uses the wrong provider, or reads stale hard-coded connection strings.

**Cause:** Design-time factories often carry old connection strings and provider setup. Upgrading EF Core tools and changing hosting/configuration can leave the factory out of sync.

**Fix:** Upgrade `Microsoft.EntityFrameworkCore.Tools` and design packages to 8.x. Update `IDesignTimeDbContextFactory` to use the same provider and configuration conventions as the app, preferably environment variables or user secrets instead of hard-coded passwords.

---

## Pitfall 15: EF Core InMemory provider behavior differs from relational SQL Server behavior

**Symptom:** Tests pass with InMemory but fail against SQL Server after migration, especially around unique constraints, relational null semantics, transactions, includes, and query translation.

**Cause:** The InMemory provider is not relational and does not enforce many SQL Server behaviors. EF Core 8 may expose more differences when query translation and model validation are updated.

**Fix:** Keep InMemory tests for pure service logic only. For relational behavior, add tests against SQLite in-memory relational mode or SQL Server via docker-compose. QA should run the test suite; migration changes should adapt tests only when behavior intentionally changes.

---

## Pitfall 16: EF Core package graph must not mix major versions

**Symptom:** Restore succeeds but runtime fails with `MissingMethodException`, `TypeLoadException`, design-time tooling errors, or provider extension methods missing.

**Cause:** `Microsoft.EntityFrameworkCore`, provider packages such as `SqlServer` and `InMemory`, `Tools`, and Identity EF packages must be version-compatible. Mixing 3.1, 6.x, 7.x, and 8.x packages is unstable.

**Fix:** Upgrade all EF Core packages together to the same 8.x version family. Ensure test projects use `Microsoft.EntityFrameworkCore.InMemory` 8.x when targeting `net8.0`.

---

## Pitfall 17: MongoDB.Driver 2.x to newer versions may require serializer and API review

**Symptom:** Build errors or runtime serialization exceptions appear around `MongoClient`, `BsonClassMap`, `Find`, LINQ queries, GUID handling, or BSON serializers.

**Cause:** MongoDB .NET/C# driver behavior has changed across 2.x releases and newer major versions. Static class-map registration, serializer conventions, LINQ provider behavior, and GUID representation are common migration pain points.

**Fix:** Upgrade the driver deliberately to a version that supports .NET 8. Review driver release notes for breaking changes. Ensure `BsonClassMap.RegisterClassMap<T>` runs only once, move mapping registration to a deterministic startup location, and add tests or smoke checks for MongoDB reads/writes.

---

## Pitfall 18: Static `BsonClassMap.RegisterClassMap<T>` can throw when registered more than once

**Symptom:** Application startup or tests fail with an exception that a class map is already registered.

**Cause:** Registering MongoDB class maps inside a context constructor can run multiple times across DI scopes, tests, or app restarts. Although checking `IsClassMapRegistered` helps, it can still be fragile under parallel initialization.

**Fix:** Centralize MongoDB mapping registration in startup code and make it idempotent/thread-safe. Avoid repeated registration inside frequently constructed services or contexts.

---

## Pitfall 19: Hard-coded connection strings and secrets become more visible during modernization

**Symptom:** Security review fails, local passwords leak into source control, or deployed .NET 8 app cannot override local connection strings cleanly.

**Cause:** Legacy apps often keep SQL Server and MongoDB connection strings directly in `appsettings.json` or design-time factories. This repository includes SQL Server `sa` credentials in app settings/factory/docker configuration.

**Fix:** Move secrets to environment variables, user secrets for local development, or a managed secret store. Use configuration binding and connection-string overrides. Keep docker-compose sample credentials only as local development defaults and document them as non-production.

---

## Pitfall 20: SQL Server connection string encryption defaults can break local development

**Symptom:** After package upgrades, SQL Server connections fail with certificate or encryption errors such as `The certificate chain was issued by an authority that is not trusted`.

**Cause:** Newer Microsoft.Data.SqlClient versions changed encryption-related defaults compared with older stacks. EF Core SQL Server provider upgrades can bring newer client behavior.

**Fix:** For local docker SQL Server, include `TrustServerCertificate=True` when encryption is enabled or configure a trusted certificate. For production, use proper TLS certificates and secure connection-string settings.

---

## Pitfall 21: Test infrastructure packages from .NET Core 3.1 may not run cleanly on .NET 8

**Symptom:** `dotnet test` cannot discover tests, the test host fails to start, or old adapters emit compatibility errors.

**Cause:** `Microsoft.NET.Test.Sdk` 16.x and older test adapters were built for older SDK/testhost behavior. .NET 8 test projects should use current test SDK and adapter packages.

**Fix:** Upgrade `Microsoft.NET.Test.Sdk`, `xunit`, and `xunit.runner.visualstudio` to .NET 8-compatible versions. Add `PrivateAssets="all"` and `IncludeAssets` metadata for test runner packages where appropriate.

---

## Pitfall 22: Nullable reference types and implicit usings can surface many warnings

**Symptom:** Enabling modern C# defaults creates a large number of nullable warnings, ambiguous usings, or unused using warnings.

**Cause:** .NET 8 templates commonly enable `ImplicitUsings` and `Nullable`, while legacy .NET Core 3.1 projects usually do not. Turning these on changes compiler analysis and available namespaces.

**Fix:** Enable modern language features intentionally. If warning volume is high, migrate nullable annotations incrementally by project or namespace. Do not suppress meaningful nullability issues that can become runtime bugs.

---

## Pitfall 23: C# language version changes may expose obsolete or ambiguous code

**Symptom:** Build warnings or errors appear after SDK upgrade even before major code changes, especially around obsolete APIs, generated code, global usings, or analyzer defaults.

**Cause:** The .NET 8 SDK uses a newer compiler, newer analyzers, and newer default language support than .NET Core 3.1.

**Fix:** Fix true obsolete API usage, pin or set `AnalysisLevel` if needed during transition, and use modern C# features only where they improve maintainability. Avoid large style-only rewrites while resolving functional migration issues.

---

## Pitfall 24: Service locator patterns conflict with modern dependency injection and testing

**Symptom:** Services resolve as null, scoped services are resolved from the root provider, tests are hard to isolate, or runtime throws scope validation errors in Development.

**Cause:** Static service locators bypass constructor injection and can capture the root `IServiceProvider`. .NET's built-in DI validates scopes more consistently in modern hosting.

**Fix:** Replace service locator calls with constructor-injected dependencies. Register abstractions (`ITaskManagerService`, etc.) where mocking/substitution is needed. Avoid resolving scoped services from the root provider.

---

## Pitfall 25: Concrete service registrations reduce testability during migration

**Symptom:** Controllers and tests require full concrete data contexts or null placeholders to instantiate services, causing brittle failures after constructor changes.

**Cause:** Legacy services are often registered and consumed as concrete classes. This makes it harder to adapt dependencies such as MongoDB, EF Core, validators, and exporters independently.

**Fix:** Introduce interfaces at service boundaries where useful. Split multi-responsibility services into focused services when migration changes already touch them. Update controllers and tests to depend on abstractions.

---

## Pitfall 26: Static helper classes hide business dependencies

**Symptom:** Tests cannot mock date/time, validation, or formatting behavior; migrated code still has hidden global dependencies.

**Cause:** Static helpers such as validators and date helpers are not injected. They make behavior difficult to replace and can block deterministic tests.

**Fix:** For business logic that needs substitution, create injectable services or use framework abstractions such as `TimeProvider` in .NET 8 for date/time concerns. Keep only pure, stable utility methods static.

---

## Pitfall 27: Synchronous EF and MongoDB calls can cause scalability and analyzer issues

**Symptom:** Migration compiles but application performance suffers under load, analyzers flag sync-over-async patterns, or request threads are blocked during I/O.

**Cause:** Legacy services frequently use synchronous `ToList()`, `SaveChanges()`, and MongoDB `ToList()` inside web request paths.

**Fix:** Convert web-facing data access paths to async APIs: `ToListAsync`, `FirstOrDefaultAsync`, `SaveChangesAsync`, MongoDB `ToListAsync`, etc. Propagate `async Task` through services and controllers.

---

## Pitfall 28: Endpoint routing and authorization order must be preserved

**Symptom:** Authenticated pages become accessible, authorization always fails, endpoints return 404, or Razor Pages stop working.

**Cause:** When moving from `Startup.Configure` to .NET 8 `Program.cs`, it is easy to reorder middleware or forget endpoint mappings.

**Fix:** Preserve order: `UseRouting()`, `UseAuthentication()`, `UseAuthorization()`, then endpoint mappings. In minimal hosting, prefer top-level `app.MapControllerRoute(...)` and `app.MapRazorPages()` after middleware registration.

---

## Pitfall 29: Razor/Identity UI static assets and endpoint mappings can be missed

**Symptom:** Identity pages, login/logout/register flows, or static assets fail after migration.

**Cause:** Identity UI relies on Razor Pages, static files, and service registrations. Migrating startup code can accidentally drop `AddRazorPages()`, `MapRazorPages()`, or static files.

**Fix:** Keep `AddRazorPages()` and `MapRazorPages()` when Identity UI is used. Ensure `UseStaticFiles()` remains before routing. Verify auth flows manually or via QA smoke tests.

---

## Pitfall 30: Docker data services may need connection timing and health checks

**Symptom:** App startup or integration checks fail intermittently because SQL Server or MongoDB containers are listening late or still initializing.

**Cause:** `docker compose up -d` starts containers asynchronously. SQL Server commonly needs extra time before accepting connections.

**Fix:** Add or use health checks/wait logic for data-layer smoke tests. Keep connection strings aligned with docker-compose ports and credentials. For SQL Server 2019 local containers, include trust/encryption settings appropriate for local development.

---

## Pitfall 31: Solution file format/tooling compatibility can surprise older commands

**Symptom:** `dotnet restore` or tooling scripts fail to find the solution, or older tooling does not understand the solution extension/format.

**Cause:** This repository uses `dotnet3-migration-demo.slnx`. Some older .NET SDKs and tools expect `.sln` and may not understand newer solution formats.

**Fix:** Verify the installed SDK supports the solution format. If needed during migration, run commands against project files directly or create/update a compatible `.sln` for tooling that requires it.

---

## Pitfall 32: Obsolete ASP.NET Core APIs may compile with warnings but hide runtime changes

**Symptom:** Migration appears successful but logs contain warnings, endpoint behavior differs, or framework analyzers recommend changed APIs.

**Cause:** APIs carried forward for compatibility can have changed defaults or modern alternatives. Examples include routing, MVC options, serializer setup, and middleware conventions.

**Fix:** Treat analyzer and obsolete warnings as migration work items. Prefer current .NET 8 patterns unless preserving legacy behavior is explicitly required.

---

## Pitfall 33: Authentication cookie and SameSite behavior may differ from old clients

**Symptom:** Login flows, external auth callbacks, or cross-site POSTs fail after migration.

**Cause:** Cookie defaults and SameSite handling evolved across ASP.NET Core versions and browsers since .NET Core 3.1.

**Fix:** Review cookie authentication and Identity cookie options. Set SameSite, SecurePolicy, and HTTPS settings intentionally for local and production environments.

---

## Pitfall 34: Data annotations and model binding can become stricter in visible ways

**Symptom:** Requests that used to bind now produce 400 responses, nullable values behave differently, or binding source inference changes action behavior.

**Cause:** ASP.NET Core model binding, nullable metadata, and `[ApiController]` conventions interact with modern C# nullability and validation behavior.

**Fix:** Add explicit binding attributes where needed, update DTO nullability to match the API contract, and update tests to assert intended 400/validation response behavior.

---

## Pitfall 35: Multi-project migrations can hide transitive dependency conflicts

**Symptom:** One project builds alone but the full solution fails due to transitive assembly conflicts or package downgrade warnings.

**Cause:** Web, data, domain, and test projects reference overlapping packages such as Newtonsoft.Json, Identity, and EF Core. Upgrading only one project can create incompatible transitive graphs.

**Fix:** Audit package references across all projects. Prefer central package management or consistent explicit versions. Resolve package downgrade warnings rather than suppressing them.

---

## Pitfall 36: Domain projects using `IdentityUser` do not need Identity EF stores

**Symptom:** After moving Identity packages to .NET 8, a non-web domain project that only contains an `AppUser : IdentityUser` may compile if it references a broad EF/Identity package, but that creates unnecessary EF Core coupling in the domain layer.

**Cause:** In .NET Core 3.1 codebases it is common to reference `Microsoft.AspNetCore.Identity.EntityFrameworkCore` wherever Identity types are used. In .NET 8, the domain project only needs the Identity store abstractions for `IdentityUser`; the data project that implements `IdentityDbContext<TUser>` needs the EF Core Identity package.

**Fix:** Reference `Microsoft.Extensions.Identity.Stores` from the domain project for `IdentityUser`, and reference `Microsoft.AspNetCore.Identity.EntityFrameworkCore` explicitly from the data project that owns `IdentityDbContext<TUser>`.

---

## Pitfall 37: EF Core migration snapshots generated by 3.1 can use removed fluent APIs

**Symptom:** Building old migration snapshot code on EF Core 8 fails on index metadata calls such as `.HasName(...)`.

**Cause:** EF Core 3.x generated snapshot code used `HasName` for database index names. EF Core 8 uses `HasDatabaseName` for index database names.

**Fix:** Update migration snapshots from `.HasName("...")` to `.HasDatabaseName("...")`, or regenerate migrations/snapshots with EF Core 8 after verifying schema compatibility.

---

## Pitfall 38: Enabling full nullable analysis during a large migration can obscure compile-blocking errors

**Symptom:** The first .NET 8 build emits many nullable initialization warnings from legacy POCOs, view models, EF entities, and DTOs before the real migration errors are easy to see.

**Cause:** Legacy .NET Core 3.1 projects typically did not annotate reference nullability. Turning on `<Nullable>enable</Nullable>` immediately enables both annotations and warnings across the whole codebase.

**Fix:** For a compile-focused framework migration, use `<Nullable>annotations</Nullable>` initially so modern nullable annotations are available without introducing a warning flood. Re-enable full nullable warnings in a dedicated hardening pass after the framework/package migration is stable.

---

## Pitfall 39: Local SQL Server Docker connections may fail after EF Core 8 provider upgrades without explicit certificate settings

**Symptom:** The app or design-time EF tooling can fail to connect to the local SQL Server Docker container with TLS/certificate trust errors after package upgrades.

**Cause:** EF Core 8 brings newer SQL Server client behavior where encryption/certificate defaults are stricter than many .NET Core 3.1 local-development connection strings expected.

**Fix:** For local Docker-only development strings, add explicit development settings such as `TrustServerCertificate=True;Encrypt=False;`. Use proper TLS certificates and secure connection-string policy for production.

---

## Pitfall 40: EF Core 8 InMemory enforces required properties inferred from nullable reference types

**Symptom:** Tests that use `Microsoft.EntityFrameworkCore.InMemory` fail on `SaveChanges()` with `DbUpdateException` saying required properties are missing, even though the same columns were nullable in the legacy EF Core 3.1 migration or model snapshot.

**Cause:** After enabling nullable annotations during the .NET 8 migration, non-nullable reference properties on EF entities are treated as required by EF Core conventions. EF Core 8's InMemory provider validates these required properties when saving. Legacy entities can therefore become accidentally stricter if properties such as optional descriptions, audit fields, foreign keys, or navigations are left as `string`/non-nullable references while the existing database schema and domain rules allow `null`.

**Fix:** Align C# nullability and fluent model configuration with the intended schema/domain contract. Mark truly optional entity properties as nullable (for example `string? Description`, `string? CreatedBy`, `string? OwnerId`, nullable navigation properties) and, where preserving legacy schema matters, add explicit `.IsRequired(false)` fluent configuration. Populate audit fields such as `CreatedBy` in creation paths when the current owner/user is known, but do not make optional legacy columns required unless a migration intentionally changes the database contract.
