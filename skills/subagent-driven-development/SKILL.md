---
name: subagent-driven-development
description: Use when executing Standard implementation plans with independent entities using subagents in the current session
---

# Subagent-Driven Development — Standard Entity Lifecycle

## Overview

Execute a Standard plan by dispatching a fresh subagent per entity, with two-stage review after each: spec fidelity FIRST, then standard compliance SECOND.

**Why subagents:** Fresh context per entity prevents implementor confusion. Precisely crafted prompts with entity spec + Standard references ensure correct patterns. Subagents never inherit your session history — you construct exactly what they need.

**Core principle:** Fresh subagent per entity + two-stage review (spec then standard) = high quality, correct Standard architecture.

## When to Use

```dot
digraph when_to_use {
    "Have Standard implementation plan?" [shape=diamond];
    "Entities mostly independent?" [shape=diamond];
    "Subagents available?" [shape=diamond];
    "subagent-driven-development" [shape=box];
    "executing-plans (manual)" [shape=box];
    "Write plan first" [shape=box];

    "Have Standard implementation plan?" -> "Entities mostly independent?" [label="yes"];
    "Have Standard implementation plan?" -> "Write plan first" [label="no — use standardpowers:writing-plans"];
    "Entities mostly independent?" -> "Subagents available?" [label="yes"];
    "Entities mostly independent?" -> "executing-plans (manual)" [label="no — tightly coupled"];
    "Subagents available?" -> "subagent-driven-development" [label="yes"];
    "Subagents available?" -> "executing-plans (manual)" [label="no"];
}
```

**vs. executing-plans:**
- Subagent-driven: fresh context per entity, automatic review dispatch, faster iteration
- Executing-plans: manual execution when subagents are not available

## The Process

```dot
digraph process {
    rankdir=TB;

    subgraph cluster_per_entity {
        label="Per Entity";
        "Dispatch implementer subagent" [shape=box];
        "Implementer asks questions?" [shape=diamond];
        "Answer questions" [shape=box];
        "Implementer: scaffold + TDD + report" [shape=box];
        "Dispatch Spec Fidelity Reviewer" [shape=box];
        "Spec reviewer passes?" [shape=diamond];
        "Implementer fixes spec gaps" [shape=box];
        "Dispatch Standard Compliance Reviewer" [shape=box];
        "Standard reviewer passes?" [shape=diamond];
        "Implementer fixes standard issues" [shape=box];
        "Run verification-before-completion" [shape=box];
        "Entity complete" [shape=box];
    }

    "Read plan, extract all entities, create task list" [shape=box];
    "More entities?" [shape=diamond];
    "Integrate shared files + full build" [shape=box];
    "Use finishing-a-development-branch" [shape=box style=filled fillcolor=lightgreen];

    "Read plan, extract all entities, create task list" -> "Dispatch implementer subagent";
    "Dispatch implementer subagent" -> "Implementer asks questions?";
    "Implementer asks questions?" -> "Answer questions" [label="yes"];
    "Answer questions" -> "Dispatch implementer subagent";
    "Implementer asks questions?" -> "Implementer: scaffold + TDD + report" [label="no"];
    "Implementer: scaffold + TDD + report" -> "Dispatch Spec Fidelity Reviewer";
    "Dispatch Spec Fidelity Reviewer" -> "Spec reviewer passes?";
    "Spec reviewer passes?" -> "Implementer fixes spec gaps" [label="no"];
    "Implementer fixes spec gaps" -> "Dispatch Spec Fidelity Reviewer" [label="re-review"];
    "Spec reviewer passes?" -> "Dispatch Standard Compliance Reviewer" [label="yes"];
    "Dispatch Standard Compliance Reviewer" -> "Standard reviewer passes?";
    "Standard reviewer passes?" -> "Implementer fixes standard issues" [label="no"];
    "Implementer fixes standard issues" -> "Dispatch Standard Compliance Reviewer" [label="re-review"];
    "Standard reviewer passes?" -> "Run verification-before-completion" [label="yes"];
    "Run verification-before-completion" -> "Entity complete";
    "Entity complete" -> "More entities?";
    "More entities?" -> "Dispatch implementer subagent" [label="yes"];
    "More entities?" -> "Integrate shared files + full build" [label="no"];
    "Integrate shared files + full build" -> "Use finishing-a-development-branch";
}
```

**Key difference from superpowers:** The Standard has TWO distinct review stages with different mandates. Spec fidelity runs FIRST (is the right thing built?). Standard compliance runs SECOND (is it built correctly?). This order matters — there is no point checking Standard compliance on code that does not match the spec.

## Subagent Roles

### Implementer Subagent

Receives: entity assignment, full spec text, reference examples, Standard skills.

Runs the full entity lifecycle:
1. **Scaffold** — invoke `standardpowers:entity-scaffolding` pattern (model, exceptions, broker, service, tests)
2. **TDD per operation** — for each CRUD operation:
   - Logic test `[Fact]` → RED → GREEN
   - Validation tests `[Theory]+[MemberData]` → RED → GREEN
   - Exception tests `[Theory]+[MemberData]` → RED → GREEN
   - Refactor
3. **Build + test** — verify everything compiles and passes
4. **Report** — status, files, test results, concerns

Does NOT self-review. Does NOT dispatch reviewers. Returns work to parent.

### Spec Fidelity Reviewer

Dispatched by parent after implementer reports DONE.

**Checks:** implementation vs design spec. Every property, every CRUD operation, every relationship. Nothing missing, nothing extra.

**Does NOT check:** Standard compliance, code quality, naming patterns.

Use prompt template from `standardpowers:requesting-code-review`.

### Standard Compliance Reviewer

Dispatched by parent ONLY after spec fidelity reviewer passes.

**Checks:** code vs Standard rules. Broker logic, service patterns, TryCatch, ProcessValidations, exception hierarchy, test patterns, file structure.

**Does NOT check:** Whether the right features were built.

Use prompt template from `standardpowers:requesting-code-review`.

## Model Selection

Use the least powerful model that can handle each role:

| Role | Complexity | Model Tier |
|------|-----------|------------|
| Implementer (simple entity, 3-5 properties, CRUD only) | Mechanical | Fast/cheap |
| Implementer (complex entity, many validations, FK relationships) | Judgment | Standard |
| Spec Fidelity Reviewer | Pattern matching | Fast/cheap |
| Standard Compliance Reviewer | Architectural judgment | Standard or capable |
| Parent/Controller | Coordination, integration | Most capable |

**Signals for upgrading model tier:**
- Entity has more than 8 properties
- Complex validation rules (cross-field, date ranges, status transitions)
- FK relationships requiring careful configuration
- Processing or Orchestration layer (not just Foundation)

## Handling Implementer Status

**DONE:** Proceed to spec fidelity review.

**DONE_WITH_CONCERNS:** Read concerns carefully.
- Concerns about correctness or missing spec clarity → address before review
- Concerns about file size or patterns → note and proceed to review (reviewer will catch real issues)

**NEEDS_CONTEXT:** Implementer needs information not provided.
- Missing property types or relationships → provide from spec and re-dispatch
- Unclear validation rules → clarify and re-dispatch
- Missing reference examples → provide and re-dispatch

**BLOCKED:** Implementer cannot complete the task.
1. Context problem → provide more context, re-dispatch same model
2. Complexity problem → re-dispatch with more capable model
3. Task too large → break entity into smaller pieces (e.g., Foundation first, then Processing)
4. Spec problem → escalate to user

**Never** ignore an escalation or force retry without changes.

## Review Loop

When a reviewer finds issues:

```
1. Implementer subagent (same or new) fixes the issues
2. SAME reviewer re-reviews (fresh dispatch, no memory of previous attempt)
3. Repeat until reviewer passes
4. THEN move to next reviewer (or entity complete if both passed)
```

**Important:** When the Standard Compliance reviewer finds issues and implementer fixes them, do NOT re-run the Spec Fidelity reviewer unless the fix changed what was built (not just how). If the fix was purely structural (renamed method, moved code to correct partial file), spec fidelity does not need re-review. If the fix added or removed functionality, re-run spec fidelity.

## Independent Entities: Parallel Dispatch

If the plan identifies entities as independent (no FK relationships, no shared dependencies):

- Dispatch one implementer subagent per independent entity simultaneously
- Use `standardpowers:dispatching-parallel-agents` for safe parallelisation
- Each agent gets its own entity's full context
- After ALL agents return, review each entity individually (not batched)
- Do NOT parallelise dependent entities

## Example Workflow

```
Parent: I am using Subagent-Driven Development to execute this plan.

[Read plan: 3 entities — Student, Teacher, Course]
[Student and Teacher are independent. Course has FK to both.]

Phase 1: Student + Teacher (parallel)

[Dispatch Student implementer subagent with full spec + references]
[Dispatch Teacher implementer subagent with full spec + references]

Student implementer: "Should StudentNumber be string or int?"
Parent: "String — alphanumeric format per spec line 12."
[Re-dispatch Student implementer with clarification]

Teacher implementer: DONE — 5 CRUD operations, 23 tests, all passing.
Student implementer: DONE — 5 CRUD operations, 21 tests, all passing.

[Dispatch Spec Fidelity Reviewer for Student]
Spec reviewer: PASS — all properties, all operations implemented.

[Dispatch Standard Compliance Reviewer for Student]
Standard reviewer: Issue — ValidateOnAdd missing null circuit-break.
[Student implementer fixes]
[Re-dispatch Standard Compliance Reviewer]
Standard reviewer: PASS.

[Run verification-before-completion for Student]
[Student complete]

[Same review cycle for Teacher]
[Teacher complete]

Phase 2: Course (depends on Student + Teacher)

[Dispatch Course implementer with spec + note about FK relationships]
Course implementer: DONE — 5 CRUD operations, 25 tests, all passing.

[Spec fidelity review → PASS]
[Standard compliance review → PASS]
[Verification → complete]

[Integrate shared files: StorageBroker.cs, Program.cs, DbContext]
[Full build + full test suite: 69 tests, 0 failures]

[Use standardpowers:finishing-a-development-branch]
```

## Red Flags

**Never:**
- Start implementation on main/master without explicit user consent
- Skip spec fidelity review ("standard compliance is enough")
- Skip standard compliance review ("spec fidelity is enough")
- Start standard compliance review before spec fidelity passes (wrong order)
- Dispatch parallel implementers for dependent entities (FK relationships)
- Let implementer self-review replace actual dual-reviewer dispatch
- Batch multiple entities into one review
- Make implementer read plan file (provide full text instead)
- Skip review loops (reviewer found issues = implementer fixes = reviewer re-reviews)
- Proceed with unfixed issues from either reviewer
- Move to next entity while either review has open issues

**If implementer asks questions:**
- Answer clearly and completely
- Provide additional context from the spec
- Do not rush them into implementation

**If reviewer finds issues:**
- Implementer (same or fresh subagent) fixes them
- Reviewer reviews again (fresh dispatch)
- Repeat until approved
- Do not skip the re-review

## Integration

**Required workflow skills:**
- `standardpowers:using-git-worktrees` — set up isolated workspace before starting
- `standardpowers:entity-scaffolding` — subagents use this for scaffolding
- `standardpowers:test-driven-development` — subagents follow TDD for each entity
- `standardpowers:requesting-code-review` — reviewer prompt templates
- `standardpowers:verification-before-completion` — per-entity verification
- `standardpowers:finishing-a-development-branch` — complete development after all entities

**Reference skills (subagents consult as needed):**
- `standardpowers:layer-navigation` — layer placement decisions
- `standardpowers:exception-mapping` — exception handling decisions

**Alternative workflow:**
- `standardpowers:executing-plans` — manual execution when subagents are not available
