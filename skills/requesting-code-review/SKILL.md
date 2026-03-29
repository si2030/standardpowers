---
name: requesting-code-review
description: Use when completing any entity, phase, or feature in a Standard project — orchestrates the mandatory dual-reviewer gate with spec fidelity and standard compliance reviewers in parallel
---

# Requesting Code Review — Dual Reviewer Gate

## Overview

Every entity, every phase goes through TWO independent reviewer agents before it is considered done. This is the key quality mechanism in StandardPowers.

**Core principle:** Two reviewers with different mandates, dispatched in parallel, neither seeing the implementor's conversation. Both must pass. No exceptions.

**Violating the letter of this rule is violating the spirit of this rule.**

## When to Review

**Mandatory — no negotiation:**
- After completing each entity's Foundation layer (Logic + Validation + Exception tests all green)
- After completing each entity's Processing layer (if applicable)
- After completing each entity's Orchestration layer (if applicable)
- After completing Exposer work for an entity
- Before any merge to main/master

**Optional but valuable:**
- When stuck on a design decision (fresh perspective from both angles)
- Before refactoring existing Standard code
- After fixing a complex bug

## The Two Reviewers

### Reviewer 1: Spec Fidelity Reviewer

**Mandate:** Does the code implement what was specified? Nothing more, nothing less.

**Checks:**
- Every property in the design spec exists in the model
- Every CRUD operation specified is implemented
- Every validation rule from the spec has a corresponding test
- No extra features, methods, or properties beyond what was specified
- Correct entity relationships match the spec
- Test coverage matches what was planned (Logic + Validation + Exception per operation)

**Does NOT check:** Standard compliance, code quality, naming patterns. That is Reviewer 2's job.

### Reviewer 2: Standard Compliance Reviewer

**Mandate:** Does the code follow The Standard's rules? Correct patterns, correct layers, correct naming.

**Checks (consult `standardpowers:layer-navigation` and `standardpowers:exception-mapping` for reference):**
- Broker has zero business logic (no if/switch/while/for containing business decisions)
- Foundation Service: one storage broker call per public method
- Every public method wrapped in TryCatch
- ProcessValidations used (not ad-hoc if/throw for field validation)
- Validation order: structural then logical then external
- Exception mapping covers all caught types with correct categorization
- Processing Service (if exists): exactly one Foundation dependency
- Orchestration (if exists): Two-Three Florance pattern
- Models are anemic — no logic, no constructors, no data annotations
- Partial class files follow dot-notation naming (`Service.Validations.Add.cs`)
- No file exceeds ~200 LOC
- `VerifyNoOtherCalls()` on every mock in every test
- All Theory tests use `[MemberData]` (no `[InlineData]`)
- Business verbs in services (Add/Retrieve/Modify/Remove), technology verbs in brokers (Insert/Select/Update/Delete)
- No same-level service calls (Foundation never calls Foundation)
- Flow direction is strictly downward

**Does NOT check:** Whether the right features were built. That is Reviewer 1's job.

## How to Dispatch

### Step 1: Gather Inputs

Before dispatching, collect:

```
FOR BOTH REVIEWERS:
  - List of all files implemented for this entity/phase
  - Git diff showing all changes: git diff {BASE_SHA}..{HEAD_SHA}

FOR SPEC FIDELITY REVIEWER (additional):
  - The design spec (or plan section) describing what should be built
  - The entity's property list from the spec

FOR STANDARD COMPLIANCE REVIEWER (additional):
  - The Standard rules summary (from layer-navigation + exception-mapping skills)
  - Reference examples from references/foundations/ for comparison
```

### Step 2: Dispatch BOTH Reviewers IN PARALLEL

The two reviewers are completely independent. They have different mandates, different checklists, and different expertise. Always dispatch them simultaneously using the Agent tool.

**Spec Fidelity Reviewer prompt — use `spec-fidelity-reviewer.md`:**

```
You are the SPEC FIDELITY reviewer for {Entity} ({Layer} layer).

Your ONLY job: verify the implementation matches the specification.
You do NOT check code quality, naming, or Standard compliance.

## Design Spec
{PASTE THE RELEVANT SPEC SECTION}

## Entity Properties (from spec)
{PASTE PROPERTY LIST}

## Files to Review
{LIST ALL FILES WITH PATHS}

## Review
Read every file. Compare against the spec line by line.

Report:
- MISSING: Requirements in the spec that are not implemented
- EXTRA: Code that was built but not in the spec
- MISMATCH: Implementation that differs from what was specified
- COVERAGE: Are all CRUD operations tested (Logic [Fact], Validation [Theory], Exception [Theory])?

If everything matches: "PASS — all spec requirements implemented, nothing extra."
If issues found: List each with file:line reference and what the spec says vs what was built.
```

**Standard Compliance Reviewer prompt — use `standard-compliance-reviewer.md`:**

```
You are the STANDARD COMPLIANCE reviewer for {Entity} ({Layer} layer).

Your ONLY job: verify the code follows The Standard architecture rules.
You do NOT check whether the right features were built.

## Standard Rules Reference
{PASTE RELEVANT RULES FROM layer-navigation AND exception-mapping}

## Reference Examples
{PASTE OR REFERENCE relevant files from references/foundations/}

## Files to Review
{LIST ALL FILES WITH PATHS}

## Checklist — verify EACH item:

BROKER:
- [ ] Zero business logic (no if/switch/while with business decisions)
- [ ] Verbs match technology (Insert/Select/Update/Delete for storage)
- [ ] One partial file per entity

FOUNDATION SERVICE:
- [ ] Business verbs (Add/Retrieve/Modify/Remove)
- [ ] Every public method wrapped in TryCatch
- [ ] One storage broker call per public method
- [ ] ProcessValidations used for field validation
- [ ] Validation order: null circuit-break, then structural, then logical, then external
- [ ] No same-level service calls

EXCEPTION HANDLING:
- [ ] All 11 exception classes present and correctly typed
- [ ] TryCatch catches in correct order (most specific first)
- [ ] SQL error codes mapped correctly (2627, 2601, 547, 1205, 1222)
- [ ] Four helper methods (CreateValidation, CreateDependencyValidation, CreateDependency, CreateService)

MODELS:
- [ ] Anemic — no logic, no constructors, no data annotations
- [ ] Properties use correct C# types

TESTS:
- [ ] Logic tests use [Fact]
- [ ] Validation and Exception tests use [Theory] + [MemberData]
- [ ] MemberData in dedicated partial files
- [ ] VerifyNoOtherCalls() on every mock in every test
- [ ] DeepClone used for expected values
- [ ] Random data via ObjectFiller

STRUCTURE:
- [ ] Partial class files follow dot-notation naming
- [ ] No file exceeds ~200 LOC
- [ ] Correct namespace structure

If everything passes: "PASS — Standard compliant."
If issues found: List each with file:line reference, which rule is violated, and what the fix is.
```

### Step 3: Collect Both Reports

Wait for both reviewers to return. Read both reports completely before acting.

### Step 4: Handle Results

**If BOTH reviewers pass:**
Proceed to `standardpowers:verification-before-completion`.

**If EITHER reviewer flags issues:**

1. Read findings carefully — do not blindly agree (see `standardpowers:receiving-code-review`)
2. Verify each finding against the actual code
3. Fix confirmed issues
4. RE-REVIEW: Dispatch BOTH reviewers again with fresh context
   - Fresh context means a new agent dispatch — no memory of previous attempt
   - Both reviewers re-review, not just the one that found issues
   - This prevents fix-one-break-another scenarios
5. Repeat until both pass

**If reviewers contradict each other:**
The spec fidelity reviewer says something is missing, but the standard compliance reviewer says adding it would violate a Standard rule. This indicates a spec problem. Escalate to the user — do not resolve architectural contradictions unilaterally.

## Integration with Other Skills

```
standardpowers:entity-scaffolding  →  standardpowers:test-driven-development
                                                    ↓
                                       standardpowers:requesting-code-review (THIS)
                                         ├── Spec Fidelity Reviewer (parallel)
                                         └── Standard Compliance Reviewer (parallel)
                                                    ↓
                                       BOTH PASS? → standardpowers:verification-before-completion
                                       EITHER FAILS? → Fix → RE-REVIEW (both, fresh context)
```

## Red Flags

| Thought | Reality |
|---------|---------|
| "This entity is simple, skip review" | EVERY entity goes through dual review. Simple code has subtle bugs. |
| "I'll just run one reviewer" | Both reviewers are mandatory. They catch different classes of issues. |
| "The spec reviewer passed, skip standard review" | Spec-correct code can still violate Standard rules. Both must pass. |
| "I'll review it myself instead of dispatching agents" | Implementor-reviewing-own-work is blind to their own assumptions. |
| "Let me fix the issue and skip re-review" | Fresh re-review catches fix-one-break-another. Always re-review both. |
| "Reviews are slowing me down" | Reviews catch issues that cost 10x more to fix later. |
| "I'll batch multiple entities into one review" | One entity per review. Mixed reviews miss entity-specific issues. |

## Never

- Skip review because "it is simple"
- Proceed with either reviewer flagging issues
- Let the implementor self-review replace the dual-reviewer gate
- Dispatch reviewers sequentially when they can run in parallel
- Re-review only the reviewer that failed (both get fresh re-review)
- Merge without both reviewers passing
