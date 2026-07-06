# Conversion manifest — overcut-demo-dotnet-migrator

## 1. Summary

Source is not a known orchestration framework — it is a **plain prompt file** (`Prompt.md`) defining two agent personas (a "Backend Agent" that migrates .NET 3.1 → .NET 8 and a "QA Agent" that verifies via tests), plus a `README.md` carrying durable migration knowledge (10 intentionally embedded pitfalls, the test procedure). Converted via the generic fallback into **3 skills, 2 agents, 1 workflow**. Headline open items: both `modelKey`s are placeholders, the workflow trigger is a `manual` placeholder, the QA agent's `baseAgentType` was defaulted to `Custom`, and the research web-search MCP (`brave-search` recommended, Tavily named as an alternative in the source) needs to be installed and its API-key secret created.

## 2. Source → target mapping

| Source (file · construct) | Overcut artifact | Notes |
|---|---|---|
| `Prompt.md` · "Backend Agent" persona (Goal + Instructions) | agent `dotnet-migration-engineer` (`SeniorDeveloper`) | baseAgentType inferred from "implements code changes" signal |
| `Prompt.md` · "QA Agent" persona | agent `dotnet-migration-qa` (`Custom`) | defaulted; runs tests, doesn't review diffs, so no clear enum match |
| `Prompt.md` · "Research" section | workflow step `research` (`agent.run`) + skill `migration-knowledgebase-maintenance` | "use brave search MCP or Tavily mcp" → MCP recommendation on the engineer |
| `Prompt.md` · "Knowledge preserve (Feedback loop)" section | skill `migration-knowledgebase-maintenance` | the self-learning Knowledgebase.md practice, kept reusable across repos |
| `Prompt.md` · migrate → QA → fix → re-test loop ("only once the QA manage to run… with no errors… task is done") | workflow step `migrate-and-verify` (`agent.session`, sub-agents: engineer + qa) | iterative loop → session, per the loop rule |
| `Prompt.md` · "Setup" (docker-compose data layer) | folded into agent instructions + QA skill | see also Dropped |
| `README.md` · "Known Pitfalls" (10 items) + migration guidance from `Prompt.md` Instructions | skill `dotnet3-to-dotnet8-migration-playbook` | attached to the engineer |
| `README.md` · "Running Tests" + "Getting Started" (docker compose, restore/build/test, zero-failures criterion) | skill `dotnet-migration-test-verification` | attached to the QA agent |
| implicit "operate on this repo" | workflow steps `identify` (`repo.identify`) + `clone` (`git.clone`) | required upstream of any code-touching agent step |

## 3. Dropped as plumbing

- **"Install .NET 3 and .NET 8" as literal setup steps** (`Prompt.md` Setup) — Overcut owns the execution environment; the *intent* (both SDKs must be available for dual-platform compilation) was kept as one sentence in the engineer's instructions rather than as an install procedure.
- **`README.md` app-run instructions** (`dotnet run --project LegacyTaskApp.Web`, localhost URLs, prerequisites/download links) — how to run the demo app locally, not agent business logic.
- **The application source code itself** (`LegacyTaskApp.*` projects, `docker-compose.yml`) — this is the *subject* of the migration, not automation logic to convert. The docker-compose *usage* (simulate SQL + Mongo for tests) was kept in the QA skill.
- Nothing else was dropped — the source had no orchestration framework config (no retries, k8s specs, or graph wiring) to strip.

## 4. TODOs

### Placeholders to fill
- [ ] `dotnet-migration-engineer.agent.json`: set `modelKey` to a key from the workspace LLM registry (currently `<workspace-default>`).
- [ ] `dotnet-migration-qa.agent.json`: same.
- [ ] `dotnet3-to-dotnet8-migration.workflow.json`: set `defaultModelKey`.
- [ ] Confirm `baseAgentType` for `dotnet-migration-qa` (defaulted to `Custom`; no enum matches "test runner").
- [ ] Confirm `baseAgentType: SeniorDeveloper` for `dotnet-migration-engineer` (inferred from "writes/edits code").
- [ ] Trigger: source has no event — placeholder `{ "event": "manual" }`. Define the real trigger (e.g. a slash command or `custom_event`) if runs should start any other way.
- [ ] `timeoutMs` (2 h) and per-step durations are converter estimates, not source values — adjust to taste.

### Integrations to wire
- [ ] Agent `dotnet-migration-engineer` needs web search for the research phase → assign MCP `brave-search` (allowedTools: `brave_web_search`) + secret `BRAVE_API_KEY`. Confidence: high. The source equally allows **Tavily** — if preferred, swap the MCP recommendation and use `TAVILY_API_KEY` instead.
- [ ] The QA agent runs `docker compose` and `dotnet test` — confirm the project's execution environment provides Docker and both .NET SDKs; no MCP config was fabricated for this.

### Secrets to create (by name, never value)
- [ ] `BRAVE_API_KEY` — for the engineer's research MCP (or `TAVILY_API_KEY` if you choose Tavily).
- Note: `appsettings.json` in the target codebase hardcodes SQL/Mongo credentials — that is an intentional demo pitfall *inside the code being migrated* (README pitfall #10), not automation config, so it was not carried into any artifact.

### Trigger conditions to narrow
- None — the manual placeholder has no conditions.

## 5. Import steps (optional — via the `overcut-api` skill)

1. Commit the three `overcut-out/skills/<name>/` folders into a git repo connected to the target project → `createSkill` / `createSkills` for each (`path` + `ref`).
2. `createAgent` for each `agents/*.agent.json`, then `assignSkillsToAgent` (engineer ← playbook + knowledgebase skills; qa ← test-verification skill), `assignMcpServersToAgent` (engineer ← brave-search, once installed), and `setAgentSecrets` (engineer ← `BRAVE_API_KEY`, after the secret exists).
3. `createWorkflow` (or `importWorkflow` with `agentMapping` from `agentRefs`) for `workflows/dotnet3-to-dotnet8-migration.workflow.json`. This edits the **draft** — review in the UI, then `commitWorkflow` to go live.

Do not create secret values, `commitWorkflow`, or trigger runs without explicit confirmation.
