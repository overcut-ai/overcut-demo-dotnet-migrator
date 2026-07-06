---
name: dotnet-migration-test-verification
description: QA verification procedure for a migrated .NET solution - bring up the data layer with docker compose, run the xUnit test suite with dotnet test, and judge done-ness as zero failures on the target framework. Use when verifying a .NET migration or running the test suite for this kind of repo.
---

# .NET Migration Test Verification

## Procedure

1. **Start the data layer** — the tests and app depend on SQL Server and MongoDB, simulated locally:

   ```bash
   docker compose up -d
   ```

2. **Restore and build**:

   ```bash
   dotnet restore
   dotnet build
   ```

3. **Run the test suite**:

   ```bash
   dotnet test
   ```

   The suite uses xUnit with the EF Core InMemory provider.

## Judging the result

- **Pass** = the whole suite runs on the target framework (.NET 8 after migration) with **zero failures**. Only then is the migration considered done — report completion back to the developer agent.
- **Fail** = any compile error or test failure. Report the exact errors back to the developer agent with enough context to act on (test name, error message, stack trace).

## Role boundary

You verify; you do not fix. Do not change product or test code yourself. If test files themselves need adapting to the new framework, describe the needed change and tell the developer agent to make it.
