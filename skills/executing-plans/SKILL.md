---
name: executing-plans
description: Use when you have a written Standard implementation plan to execute — guides phase-by-phase entity building with mandatory review gates and verification checkpoints
---

# Executing Plans — Standard Execution Engine

## Overview

Load a Standard implementation plan, review it critically, execute each phase in order, and invoke mandatory review gates at every checkpoint.

**Core principle:** Plans are executed phase by phase, entity by entity, with dual-reviewer gates at every checkpoint. No skipping gates. No batching reviews.

**Announce at start:** "I am using the executing-plans skill to implement this plan."

**Note:** If subagents are available (e.g., Claude Code Agent tool), use `standardpowers:subagent-driven-development` instead — it provides fresh-context implementers and automatic review dispatch. This skill is for when you are executing the plan yourself.

## The Process

### Step 1: Load and Review Plan

1. Read the plan file completely
2. Review critically — identify any concerns:
   - Are entity dependencies correctly ordered? (FK targets before FK sources)
   - Are layers correctly assigned? (Foundation before Processing before Orchestration)
   - Are there missing entities that other entities depend on?
   - Does the plan include review gates after each entity?
3. **If concerns:** Raise them with the user before starting. Do NOT proceed with a plan you believe has structural problems.
4. **If no concerns:** Proceed to execution.

### Step 2: Execute Phases

For each phase in the plan, follow this cycle:

```
FOR EACH PHASE:
  FOR EACH ENTITY in the phase:
    1. SCAFFOLD:  Invoke standardpowers:entity-scaffolding
                  Generate all files for this entity at the specified layer

    2. TDD:       Invoke standardpowers:test-driven-development
                  For each CRUD operation:
                    Logic test [Fact] → RED → GREEN
                    Validation tests [Theory+MemberData] → RED → GREEN
                    Exception tests [Theory+MemberData] → RED → GREEN
                    Refactor (check file sizes, DRY, naming)

    3. CONSULT:   At decision points during implementation:
                  - "Which layer?" → standardpowers:layer-navigation
                  - "Which exception?" → standardpowers:exception-mapping
                  These are reference skills — consult as needed, not sequentially

    4. REVIEW GATE (MANDATORY):
                  Invoke standardpowers:requesting-code-review
                  Dispatch BOTH reviewers in parallel:
                    - Spec Fidelity Reviewer (code vs spec)
                    - Standard Compliance Reviewer (code vs Standard rules)
                  BOTH must pass before proceeding.
                  If either fails → fix → re-review BOTH (fresh context)

    5. VERIFY:    Invoke standardpowers:verification-before-completion
                  Run the full 16-item Standard verification checklist
                  Every item checked with evidence

    6. NEXT:      Only after verify passes → move to next entity or next phase
```

### Step 3: Handle Independent Entities

If the plan identifies entities as independent (no FK relationships, no shared dependencies):

- **Subagents available:** Delegate to `standardpowers:dispatching-parallel-agents` — one agent per independent entity
- **No subagents:** Execute sequentially but note that order between independent entities does not matter

### Step 4: Handle Layer Progression

Within a single entity that spans multiple layers:

```
Foundation MUST complete (including review gate) before Processing starts.
Processing MUST complete (including review gate) before Orchestration starts.
Orchestration MUST complete (including review gate) before Exposer starts.
```

This is not optional. Processing depends on Foundation. You cannot test Processing without a working Foundation.

### Step 5: Complete Development

After ALL phases are complete and verified:

1. Run full test suite one final time: `dotnet test`
2. Run full build: `dotnet build`
3. Verify zero failures and zero warnings
4. Invoke `standardpowers:finishing-a-development-branch`
5. Follow that skill to verify, present options, execute choice

## When to Stop and Ask

**STOP executing immediately when:**
- A review gate finds issues you cannot resolve (architectural contradiction)
- An entity's tests reveal a design problem in the spec
- A dependency entity is missing from the plan
- You discover a Florance violation that requires plan restructuring
- TDD reveals the spec is under-specified (missing properties, unclear relationships)
- Build fails for reasons unrelated to the current entity

**Ask for clarification rather than guessing.** A wrong guess in entity A cascades to entities B, C, D.

## When to Revisit Earlier Phases

**Return to a completed phase when:**
- A later entity reveals a missing property on an earlier entity's model
- Integration testing shows an FK relationship was specified incorrectly
- A Processing Service reveals the Foundation needs an additional method

**Revisiting requires:**
1. Update the earlier entity (model, service, tests)
2. Run the earlier entity's tests to verify no regressions
3. Run the review gate again for the earlier entity
4. Then continue with the current entity

## Phase Execution Summary

| Step | Skill | Mandatory? |
|------|-------|-----------|
| Scaffold | `standardpowers:entity-scaffolding` | Yes — every new entity |
| TDD | `standardpowers:test-driven-development` | Yes — every entity, every operation |
| Layer decisions | `standardpowers:layer-navigation` | As needed — reference skill |
| Exception decisions | `standardpowers:exception-mapping` | As needed — reference skill |
| Review gate | `standardpowers:requesting-code-review` | Yes — every entity, every layer |
| Verification | `standardpowers:verification-before-completion` | Yes — every entity |
| Parallel dispatch | `standardpowers:dispatching-parallel-agents` | When independent entities exist |
| Finish | `standardpowers:finishing-a-development-branch` | Yes — after all phases |

## Red Flags

| Thought | Reality |
|---------|---------|
| "This entity is simple, skip the review gate" | EVERY entity goes through dual review. No exceptions. |
| "I'll batch three entities into one review" | One entity per review. Batching misses entity-specific issues. |
| "Processing can start before Foundation review" | Foundation must pass review before Processing starts. |
| "The plan says these are independent, but they share a table" | Shared tables = shared dependency = not independent. |
| "I'll verify at the end instead of per-entity" | Per-entity verification catches issues early. End-only verification is too late. |
| "The plan looks fine, no need to review it critically" | Plans have bugs. 30 seconds reviewing saves hours reworking. |
| "I know what the spec means without reading it" | Read the spec. Assumptions cause rework. |

## Never

- Skip a review gate, even if the entity seems simple
- Start a higher layer before the lower layer passes review
- Proceed with a plan you have concerns about without raising them
- Execute phases out of order
- Batch multiple entities into one review
- Skip verification because tests pass
- Start implementation on main/master without explicit user consent

## Integration

**Required workflow skills:**
- `standardpowers:using-git-worktrees` — set up isolated workspace before starting
- `standardpowers:entity-scaffolding` — scaffold each entity
- `standardpowers:test-driven-development` — TDD for each entity
- `standardpowers:requesting-code-review` — dual-reviewer gate per entity
- `standardpowers:verification-before-completion` — verification per entity
- `standardpowers:finishing-a-development-branch` — complete development after all phases

**Reference skills (consult as needed):**
- `standardpowers:layer-navigation` — layer placement decisions
- `standardpowers:exception-mapping` — exception handling decisions

**Alternative workflow:**
- `standardpowers:subagent-driven-development` — when subagents are available for fresh-context execution
