# StandardPowers — User Guide

> How to install, configure, and use StandardPowers to build Standard-compliant C#/.NET/Blazor systems end-to-end.

---

## Installation

### Prerequisites

- **Claude Code** (CLI, desktop app, or IDE extension)
- An existing superpowers installation is NOT required — StandardPowers is fully independent

### Install from Local Path

```bash
claude plugins add /mnt/c/Users/simon/source/repos/standardpowers
```

**Windows path equivalent:**
```
C:\Users\simon\source\repos\standardpowers
```

### Install from GitHub (once pushed)

```bash
claude plugins add github:simon/standardpowers
```

### Verify Installation

Start a new Claude Code session. You should see StandardPowers load in the session context — the `using-standardpowers` skill is injected via the SessionStart hook.

To confirm, ask Claude: "What skills do you have?" — it should list all 19 `standardpowers:*` skills.

### Coexistence with Superpowers

StandardPowers and superpowers can be installed simultaneously. They don't conflict. Claude will see both skill sets and route based on context:
- Working on a Standard-compliant C# project → StandardPowers skills activate
- Working on other projects → superpowers skills activate
- You can explicitly invoke either: `standardpowers:brainstorming` or `superpowers:brainstorming`

---

## Quick Start — Three Workflows

### Workflow 1: Build a New System from Scratch

You have an idea for a new C#/.NET system. No existing code.

```
You: "I want to build a job management system for appliance repair"

Claude invokes: standardpowers:brainstorming
  → Asks tri-nature questions (what external systems? what business logic? what UI?)
  → Identifies entities (WorkOrder, Customer, Appointment, Claim...)
  → Assesses layer depth per entity
  → Produces design spec with entity catalogue, layer map, broker inventory

You approve the spec.

Claude invokes: standardpowers:writing-plans
  → Produces implementation plan: front-end first, then entity-by-entity backend
  → Each entity: scaffold → TDD → dual review → verify
  → Independent entities marked for parallel execution

You: "Build it"

Claude invokes: standardpowers:executing-plans (or subagent-driven-development)
  → Scaffolds each entity (standardpowers:entity-scaffolding)
  → Writes tests first, then implementation (standardpowers:test-driven-development)
  → Dispatches dual reviewers after each entity (standardpowers:requesting-code-review)
  → Runs verification checklist (standardpowers:verification-before-completion)
  → Wires front-end to real services
  → Ships
```

### Workflow 2: Rebuild an Existing App Using The Standard

You have a working but non-Standard C# app (like JobsLedger). You want a clean rebuild.

```
You: "Analyse my current codebase at /path/to/solution and my docs at /path/to/docs"

Claude invokes: standardpowers:codebase-analysis + standardpowers:project-synthesis (parallel)
  → Reads every file — backend code, Blazor pages, form fields, dropdowns
  → Reads all docs — workflow descriptions, API references, specs
  → Extracts entities, business rules, properties (from UI fields!)
  → Produces merged context: "here's what your system does"

Claude invokes: standardpowers:brainstorming
  → Starts from the merged analysis, not from zero
  → Asks: "The analysis found 12 entities. Do we need all of them?"
  → Asks: "The scheduler page has these fields — does the Appointment entity need all of these?"
  → Produces Standard-compliant design spec

You approve → writing-plans → build → ship (same as Workflow 1)
```

### Workflow 3: Add an Entity to an Existing Standard Project

You already have a Standard-compliant project and need to add a new entity.

```
You: "Add an Invoice entity with these properties: Id, WorkOrderId, Amount, Tax, Status, CreatedDate"

Claude invokes: standardpowers:entity-scaffolding
  → Generates: Broker partials, anemic model, 11 exception classes,
    Foundation Service (main + Exceptions + Validations per CRUD),
    test setup + all test file stubs

Claude invokes: standardpowers:test-driven-development
  → For each CRUD operation: Logic [Fact] → Validation [Theory] → Exception [Theory]
  → RED → GREEN → REFACTOR

Claude invokes: standardpowers:requesting-code-review
  → Dispatches spec fidelity + standard compliance reviewers in parallel
  → Both must pass

Claude invokes: standardpowers:verification-before-completion
  → Runs 16-point Standard checklist with actual evidence

Done. Entity is complete, tested, reviewed, verified.
```

---

## The Skills — When Each Fires

### You Won't Invoke These Directly (Usually)

StandardPowers skills are designed to chain automatically. You describe what you want, and the skills invoke each other in the correct order. But understanding what each does helps you know what's happening.

### Entry Point Skills

| Skill | When It Fires | What It Does |
|-------|--------------|--------------|
| `using-standardpowers` | Every session start | Loads automatically. Sets defaults, routing, tri-nature thinking |
| `codebase-analysis` | "Analyse this app" / "Convert this codebase" | Reads existing code + UI, extracts entities and business rules |
| `project-synthesis` | "Here are my docs for a new project" | Absorbs docs, specs, old code into a domain specification |
| `brainstorming` | "Build something new" / "Design this" | Tri-nature decomposition, entity identification, design spec |

### Planning & Execution Skills

| Skill | When It Fires | What It Does |
|-------|--------------|--------------|
| `writing-plans` | After design is approved | Produces Standard-layered implementation plan (front-end first) |
| `executing-plans` | "Build it" / "Execute the plan" | Drives through plan step by step, invokes other skills |
| `subagent-driven-development` | Alternative to executing-plans | Fresh agent per entity, parallel where possible |
| `dispatching-parallel-agents` | Independent entities identified | Runs multiple entity build loops simultaneously |

### Build Skills

| Skill | When It Fires | What It Does |
|-------|--------------|--------------|
| `entity-scaffolding` | Plan says "build Entity X" | Generates all files for one entity (Broker → Service → Tests) |
| `test-driven-development` | After scaffolding | Logic [Fact] → Validation [Theory] → Exception [Theory] per CRUD |
| `systematic-debugging` | Test fails unexpectedly | Uses exception hierarchy as diagnostic tree |

### Quality Gate Skills

| Skill | When It Fires | What It Does |
|-------|--------------|--------------|
| `requesting-code-review` | After each entity is built | Dispatches dual reviewers in parallel |
| `receiving-code-review` | When reviewer findings come back | Handles findings — fix real issues, push back on false positives |
| `verification-before-completion` | Before marking anything done | 16-point Standard checklist with actual evidence |

### Reference Skills (Always Available)

| Skill | When to Consult | What It Provides |
|-------|----------------|-----------------|
| `layer-navigation` | "Which layer does this belong in?" | Decision tree: Broker → Foundation → Processing → Orchestration → Exposer |
| `exception-mapping` | "How should exceptions work?" | Complete hierarchy, TryCatch pattern, SQL error codes, diagnostic guide |

### Infrastructure Skills

| Skill | When It Fires | What It Does |
|-------|--------------|--------------|
| `using-git-worktrees` | Starting isolated feature work | Creates worktree with Standard structure verification |
| `finishing-a-development-branch` | All entities done | Merge/PR with Standard-specific description template |
| `writing-skills` | Creating new StandardPowers skills | TDD-for-documentation methodology |

---

## Key Concepts to Understand

### The Tri-Nature Question

Every component gets asked three questions:
1. **What's the dependency?** → External system → Broker
2. **What's the purpose?** → Business logic → Service layer
3. **What's the exposure?** → User/API → Exposer

This is automatic. You don't need to ask it — StandardPowers asks it for you during brainstorming.

### Entity-First, Not Feature-First

The Standard doesn't think in features ("scheduling feature", "claim feature"). It thinks in entities (WorkOrder, Appointment, Claim). Features emerge from entity interactions at the Orchestration layer. The brainstorming skill will guide you through entity identification.

### Front-End First Build Sequence

The implementation plan builds the Blazor front-end FIRST (with stub data), then confirms the spec against the running UI, THEN builds the backend. This is because the front-end reveals entity properties more precisely than any spec — every form field IS a property, every dropdown IS an enum.

### Dual Reviewer Gate

Every entity goes through two independent reviewers:
1. **Spec Fidelity Reviewer** — "Did we build what was designed?" Gets spec + code.
2. **Standard Compliance Reviewer** — "Did we build it correctly?" Gets code + rules.

Neither sees the implementor's conversation. Both must pass. This is non-negotiable and happens automatically.

### TDD — The Standard Way

Tests are written FIRST, always. The specific pattern:
- **Logic tests** use `[Fact]` — one happy path per CRUD operation
- **Validation tests** use `[Theory]` + `[MemberData]` — many invalid scenarios, one test method
- **Exception tests** use `[Theory]` + `[MemberData]` — many error codes, one test method

Adding test coverage means adding rows to MemberData, not writing new test methods. This is extremely efficient.

---

## Reference Code

The plugin includes annotated copies of a production Foundation Service implementation at:

```
standardpowers/references/foundations/services/   (8 C# files)
standardpowers/references/foundations/tests/       (18 C# files)
```

These are PATTERN examples, not templates. When Claude scaffolds a new entity, it follows the structural patterns from these files (TryCatch delegate, ProcessValidations, MemberData providers, dot-notation partials) but uses entity names and properties from YOUR design spec.

The annotations at the top of each file explain which patterns to carry forward and which are specific to the example entity.

---

## Tips for Best Results

### 1. Invest in the Spec

The spec is where the real work happens. The more complete your entity catalogue (every property, every relationship, every validation rule), the more deterministic the build phase becomes. A thorough spec + StandardPowers = near-mechanical implementation.

### 2. Let It Chain

Don't try to skip steps. "Just scaffold the entity, I'll write the tests manually" defeats the purpose. Let brainstorming → writing-plans → executing-plans → entity-scaffolding → TDD → review → verify run end-to-end. Each step builds on the previous.

### 3. Point It at Everything

When using `codebase-analysis` or `project-synthesis`, give it MORE context, not less. Point it at the codebase AND the docs AND the old specs AND the half-finished apps. More input = more complete entity extraction = fewer surprises during build.

### 4. Trust the Reviewers

When the dual reviewers flag something, it's usually real. The Standard Compliance Reviewer in particular is configured to be pedantic — a missing `VerifyNoOtherCalls()` on one mock in one test IS a finding. Fix it. The cost of fixing is 30 seconds. The cost of shipping it is a bug you'll find later.

### 5. Use Parallel Agents for Independent Entities

If your design has 5 entities and 3 of them have no dependencies on each other, the `dispatching-parallel-agents` skill will build all 3 simultaneously. This is where "full system in an afternoon" becomes real.

### 6. MCP Browser for Live Verification

If you have an MCP browser tool available, the `verification-before-completion` skill can use it to test every field, every form, every CRUD operation against the running app and database. This catches issues that unit tests can't — like a dropdown not being populated or a form field not binding correctly.

---

## Troubleshooting

### "StandardPowers doesn't load at session start"

Check that the plugin is installed:
```bash
claude plugins list
```

If not listed, re-install:
```bash
claude plugins add /mnt/c/Users/simon/source/repos/standardpowers
```

### "Claude uses superpowers instead of standardpowers"

Explicitly invoke: "Use standardpowers:brainstorming for this." Once invoked, StandardPowers skills chain to each other automatically.

### "The entity-scaffolding skill generated wrong file names"

Check that the entity name in the design spec matches what you told the scaffolding skill. Entity names should be PascalCase singular (Student, WorkOrder, Invoice — not Students, workOrder, INVOICE).

### "Reviewer found issues I disagree with"

Use `standardpowers:receiving-code-review` — it specifically handles pushing back on false positives. Check findings against `standardpowers:layer-navigation` and `standardpowers:exception-mapping` as authoritative sources.

---

## File Locations

| What | Path (WSL/Linux) | Path (Windows) |
|------|-------------------|----------------|
| Plugin root | `/mnt/c/Users/simon/source/repos/standardpowers` | `C:\Users\simon\source\repos\standardpowers` |
| Skills | `standardpowers/skills/*/SKILL.md` | Same, with backslashes |
| Agents | `standardpowers/agents/*.md` | Same |
| Reference services | `standardpowers/references/foundations/services/` | Same |
| Reference tests | `standardpowers/references/foundations/tests/` | Same |
| Plugin config | `standardpowers/.claude-plugin/plugin.json` | Same |
| Hooks | `standardpowers/hooks/` | Same |
| Design spec | `FPJobManager/docs/superpowers/specs/2026-03-29-standardpowers-design.md` | Same |
| Implementation plan | `FPJobManager/docs/superpowers/plans/2026-03-29-standardpowers-implementation.md` | Same |

---

## What's Next

1. **Install the plugin** — `claude plugins add /mnt/c/Users/simon/source/repos/standardpowers`
2. **Start a new session** — verify `using-standardpowers` loads
3. **Point it at JobsLedger** — "Analyse the codebase at /path/to/FPJobManager and the docs at /path/to/docs"
4. **Let it design** — brainstorming produces the Standard-compliant spec
5. **Let it plan** — writing-plans produces the entity-by-entity build sequence
6. **Let it build** — executing-plans or subagent-driven-development builds it all
7. **Verify** — MCP browser tests every field against clean DB
8. **Migrate data** — once the new system is verified, transfer from old DB
