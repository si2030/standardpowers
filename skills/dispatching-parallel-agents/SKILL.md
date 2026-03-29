---
name: dispatching-parallel-agents
description: Use when facing 2+ independent entities or tasks that can be worked on without shared state or sequential dependencies in a Standard project
---

# Dispatching Parallel Agents — Standard-Aware Parallelisation

## Overview

Delegate independent work to parallel agents, each with isolated context and focused scope. By precisely crafting their instructions, you ensure they build correct Standard code without interfering with each other.

**Core principle:** Dispatch one agent per independent entity. Let them work concurrently. Review happens back at the parent — agents do NOT self-review.

## Decision Flowchart

```dot
digraph parallel_decision {
    rankdir=TB;

    "Multiple entities/tasks?" [shape=diamond];
    "Are they independent?" [shape=diamond];
    "Can they write to different files?" [shape=diamond];
    "Sequential execution" [shape=box];
    "Parallel dispatch" [shape=box];
    "Careful — check shared files" [shape=box];

    "Multiple entities/tasks?" -> "Are they independent?" [label="yes"];
    "Multiple entities/tasks?" -> "Sequential execution" [label="no"];
    "Are they independent?" -> "Can they write to different files?" [label="yes"];
    "Are they independent?" -> "Sequential execution" [label="no — dependency chain"];
    "Can they write to different files?" -> "Parallel dispatch" [label="yes"];
    "Can they write to different files?" -> "Careful — check shared files" [label="shared files exist"];
}
```

## CAN Parallelise

These are truly independent and safe to dispatch simultaneously:

| Parallel Task | Why Safe |
|---------------|----------|
| Independent entities at same layer depth | Each entity has its own model, broker partial, service files, test files. No shared code. |
| The two reviewer agents (spec fidelity + standard compliance) | Independent mandates, read-only review, no code changes. Always parallel. |
| Broker partials for independent entities | `StorageBroker.Students.cs` and `StorageBroker.Teachers.cs` do not conflict. |
| Test files for independent entities | `StudentServiceTests.Logic.Add.cs` and `TeacherServiceTests.Logic.Add.cs` are separate files. |

## CANNOT Parallelise

These have dependencies that will cause conflicts or incorrect results:

| Sequential Task | Why Dangerous |
|-----------------|---------------|
| Foundation and Processing of same entity | Processing depends on Foundation. Cannot test Processing without working Foundation. |
| Orchestration before dependent Foundations exist | Orchestration calls Foundations. Cannot build it first. |
| Tests and implementation of same entity | TDD is sequential: RED (write test) then GREEN (implement). Cannot parallelise. |
| Writes to `StorageBroker.cs` main file | Adding DbSet properties to the shared main file. Merge conflicts guaranteed. |
| Writes to `DbContext` configuration | `OnModelCreating` is shared. Parallel writes will conflict. |
| Writes to `Program.cs` DI registration | Service registration is sequential. Parallel writes will conflict. |
| Entity A that has FK to Entity B | Entity B's model and broker must exist before Entity A's FK can be configured. |

## Shared File Strategy

Some files are shared across entities. Handle them carefully:

**Before dispatching parallel agents:**
1. Pre-create shared file scaffolding (empty DbSet declarations, DI stubs)
2. Each agent fills in their entity's portion
3. Parent integrates shared file changes after agents return

**Shared files to watch:**
- `StorageBroker.cs` (main file — DbSet properties, OnModelCreating)
- `IStorageBroker.cs` (main interface file — method declarations)
- `Program.cs` (DI registration)
- Any shared configuration or mapping files

**Safest approach:** Parent handles all shared file writes. Agents handle only entity-specific files.

## Agent Dispatch Pattern for Entities

Each agent receives everything it needs upfront. Agents do NOT read plan files — the parent provides full context.

### What Each Agent Receives

```
1. ENTITY ASSIGNMENT
   - Entity name and properties (from spec)
   - Layer to build (Foundation / Processing / Orchestration)
   - FK relationships (if any — and confirm targets exist)

2. DESIGN SPEC
   - Full text of the entity's spec section (pasted, not file reference)
   - Property types and names
   - CRUD operations required

3. REFERENCE EXAMPLES
   - Relevant files from references/foundations/ (for pattern matching)
   - Example: UserService.cs, UserServiceTests.Logic.Register.cs

4. SKILLS TO FOLLOW
   - standardpowers:entity-scaffolding — scaffold all files
   - standardpowers:test-driven-development — TDD for each operation
   - standardpowers:layer-navigation — for layer decisions
   - standardpowers:exception-mapping — for exception handling

5. BUILD COMMAND
   - dotnet build {Project}.csproj
   - dotnet test {TestProject}.csproj

6. CONSTRAINTS
   - Build entity-specific files only (do NOT touch shared files)
   - Follow TDD: RED then GREEN for each operation
   - Report back with status — do NOT self-review
```

### Agent Prompt Template

```
You are implementing the {Entity} entity at the {Layer} layer.

## Entity Specification
{PASTE FULL SPEC SECTION FOR THIS ENTITY}

## Properties
{PASTE PROPERTY LIST WITH TYPES}

## Your Job

1. Scaffold all files using entity-scaffolding patterns:
   - Model, 11 exception classes, broker partials, service + interface,
     exceptions partial, validations partial, test setup + test stubs

2. Implement via TDD (for each CRUD operation):
   - Write Logic test [Fact] → RED → implement method → GREEN
   - Write Validation tests [Theory+MemberData] → RED → implement validations → GREEN
   - Write Exception tests [Theory+MemberData] → RED → complete exception mapping → GREEN

3. Build and run tests after each GREEN step.

4. When complete, report:
   - Status: DONE | DONE_WITH_CONCERNS | BLOCKED | NEEDS_CONTEXT
   - Files created/modified
   - Test count and results
   - Any concerns

## Constraints
- Do NOT modify shared files (StorageBroker.cs main, Program.cs, DbContext)
- Do NOT review your own work — parent handles review dispatch
- Do NOT proceed to Processing layer — only build {Layer}
- Follow Standard patterns exactly (reference examples below)

## Reference Examples
{PASTE RELEVANT REFERENCE FILES}
```

### Agent Does NOT Self-Review

This is critical. The agent implements and tests. It does NOT review its own work. The parent dispatches the dual-reviewer gate (`standardpowers:requesting-code-review`) after the agent returns. This prevents implementor-reviewing-own-work blind spots.

## Verification After Agents Return

When all parallel agents report back:

```
1. READ each agent's report
   - Status: DONE? BLOCKED? NEEDS_CONTEXT?
   - Any concerns flagged?

2. INTEGRATE shared files
   - Add each entity's DbSet to StorageBroker.cs
   - Add each entity's DI registration to Program.cs
   - Add each entity's configuration to OnModelCreating

3. BUILD the full solution
   - dotnet build — must succeed with zero warnings
   - dotnet test — all tests from all entities must pass

4. REVIEW each entity
   - Dispatch dual-reviewer gate per entity (standardpowers:requesting-code-review)
   - Both reviewers must pass for each entity
   - Do NOT batch multiple entities into one review

5. VERIFY each entity
   - Run standardpowers:verification-before-completion per entity
```

## Common Mistakes

| Mistake | Fix |
|---------|-----|
| Parallel agents editing the same file | Parent handles shared files. Agents handle entity-specific files only. |
| Dispatching Foundation + Processing of same entity in parallel | Sequential. Processing depends on Foundation. |
| Skipping review because "agents followed TDD" | TDD is implementation discipline. Review is quality gate. Both required. |
| Letting agents self-review | Agents implement only. Parent dispatches reviewers. |
| Batching all entities into one review | One entity per review dispatch. |
| Not rebuilding after integrating shared files | Full build + full test after integration. Always. |
| Dispatching entities with FK dependencies in parallel | FK target entity must complete first. |
| Providing file references instead of full text | Agents should receive full text — do not make them read files. |

## When NOT to Parallelise

- Entities have FK relationships (build FK targets first)
- You are unsure if entities are truly independent (ask first)
- Shared business rules span multiple entities (Orchestration work — sequential)
- First entity in a project (establish patterns before parallelising)

## Red Flags

**Never:**
- Dispatch parallel agents for dependent entities
- Let agents modify shared files (StorageBroker main, Program.cs)
- Skip the dual-reviewer gate because agents "already tested"
- Dispatch more than one agent for the same entity
- Let agents self-review replace actual dual-reviewer dispatch
- Proceed without rebuilding after integrating parallel work
- Dispatch agents without providing complete context upfront

**Always:**
- One agent per independent entity
- Parent handles shared file integration
- Full build + test after integration
- Dual-reviewer gate per entity after agents return
- Verification per entity after review passes

## Integration

**Used by:**
- `standardpowers:executing-plans` — for independent entities within a phase
- `standardpowers:subagent-driven-development` — for parallel entity implementation

**Works with:**
- `standardpowers:requesting-code-review` — dispatched by parent after agents return
- `standardpowers:verification-before-completion` — per entity after review passes
