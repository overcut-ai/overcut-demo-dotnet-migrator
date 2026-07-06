---
name: migration-knowledgebase-maintenance
description: Self-learning knowledge-base practice for migration work - research known issues before touching code, record findings in Knowledgebase.md, and append every newly discovered pitfall so later runs on other repos start smarter. Use during any framework or platform migration task.
---

# Migration Knowledge Base Maintenance

## Research before acting

Before making any code change, research the known issues and common patterns for the specific migration at hand (e.g. .NET 3.1 → .NET 8). Use the available web-search capability to find current, authoritative guidance: official migration guides, breaking-change lists, and community-reported pitfalls.

Save the research results into a file called `Knowledgebase.md` at the repository root, organized so a future agent can scan it quickly: one entry per pitfall, with the symptom, the cause, and the fix.

## Feedback loop — preserve what you learn

If, while making code changes, you hit a pattern or issue that the research phase did not surface, **add it to `Knowledgebase.md`** immediately, in the same entry format.

The goal is a self-learning mechanism: the knowledge base keeps growing from iteration to iteration, so that the next agent running the same migration on a different repository already knows how to bypass the pitfall. Treat every surprise during the migration as a missing knowledge-base entry.
