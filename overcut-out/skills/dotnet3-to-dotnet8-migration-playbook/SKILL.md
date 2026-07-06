---
name: dotnet3-to-dotnet8-migration-playbook
description: Playbook for migrating a .NET Core 3.1 solution to .NET 8 - covers SDK/NuGet upgrades, modern language features, and the known pitfalls (hosting model, Newtonsoft.Json, synchronous middleware, EF Core, MongoDB.Driver, DI anti-patterns) that break during this upgrade. Use when upgrading or modernizing a .NET 3.x codebase to .NET 8.
---

# .NET 3.1 → .NET 8 Migration Playbook

## Approach

Migrate the solution to .NET 8 using established best practices, in this order of concern:

1. **SDK and target frameworks** — update `global.json` and every `.csproj` `TargetFramework` to `net8.0`.
2. **NuGet dependencies** — upgrade every package to a version compatible with .NET 8. Check each package's breaking-change notes for the major-version jumps involved.
3. **Code changes** — apply the known migration patterns below, then compile and fix outward from the errors.
4. **Modern language features** — adopt the latest C# features supported on .NET 8 where they improve the code (file-scoped namespaces, nullable reference types, records where appropriate, pattern matching, implicit usings).

Verify the solution still compiles on the original .NET 3.1 SDK before starting, so you have a known-good baseline to diff behavior against.

## Known pitfalls to check for

These patterns are commonly present in .NET 3.1 codebases and each one breaks, or silently changes behavior, on .NET 8:

1. **Startup.cs / IHostBuilder hosting** — `Host.CreateDefaultBuilder` + `UseStartup<Startup>()` was superseded in .NET 6+ by the minimal hosting API (`WebApplication.CreateBuilder`). Migrate `ConfigureServices`/`Configure` content into the minimal hosting model.
2. **Newtonsoft.Json as global formatter** — `AddNewtonsoftJson()` replaces `System.Text.Json` globally. Either keep the package deliberately, or migrate all `[JsonProperty]`/`[JsonIgnore]` attributes to their System.Text.Json equivalents. Do not let serialization behavior change silently.
3. **Synchronous middleware I/O** — middleware with a synchronous `Invoke(HttpContext)` that does synchronous reads/writes throws at runtime on .NET 8 because `AllowSynchronousIO` defaults to `false`. Convert to `InvokeAsync` with async I/O.
4. **EF Core 3.x patterns** — `HasAlternateKey`, `HasConversion<string>()` for enums, and `EnsureCreated()` called in repository constructors all changed behavior or were superseded in EF Core 5+. Re-verify model configuration and move schema creation out of constructors.
5. **MongoDB.Driver 2.x** — static `BsonClassMap.RegisterClassMap<T>` registration and the `Find(FilterDefinition<T>)` builder syntax have breaking changes in MongoDB.Driver 3.x.
6. **God classes** — services bundling many responsibilities (CRUD + validation + notification + export) should be split along single-responsibility lines while migrating, if in scope.
7. **Service Locator** — static classes holding `IServiceProvider` and resolved outside the DI container should be replaced with constructor injection.
8. **Static helper classes** — business logic in static classes cannot be injected or mocked; convert to injectable services where tests need to substitute them.
9. **Deep inheritance chains** — multi-level entity base-class hierarchies create fragile coupling; prefer composition where the migration forces changes anyway.
10. **Hard-coded secrets** — connection strings and passwords as plain literals in `appsettings.json` must move to environment variables or a secrets manager during the upgrade.

## Definition of done

The migration is complete only when the full test suite runs on .NET 8 with zero failures. Test execution and verification is the QA agent's job — do not run the tests yourself; hand off and act on the issues reported back.
