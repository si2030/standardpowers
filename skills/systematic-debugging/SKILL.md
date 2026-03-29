---
name: systematic-debugging
description: Use when encountering any bug, test failure, or unexpected behavior, before proposing fixes
---

# Systematic Debugging — The Standard Way

## Overview

Random fixes waste time and create new bugs. Quick patches mask underlying issues.

**Core principle:** ALWAYS find root cause before attempting fixes. Symptom fixes are failure.

**Violating the letter of this process is violating the spirit of debugging.**

## The Iron Law

```
NO FIXES WITHOUT ROOT CAUSE INVESTIGATION FIRST
```

If you haven't completed Phase 1, you cannot propose fixes.

## When to Use

Use for ANY technical issue:
- Test failures
- Bugs in production
- Unexpected behavior
- Performance problems
- Build failures
- Integration issues
- Exception handling surprises

**Use this ESPECIALLY when:**
- Under time pressure (emergencies make guessing tempting)
- "Just one quick fix" seems obvious
- You've already tried multiple fixes
- Previous fix didn't work
- You don't fully understand the issue

**Don't skip when:**
- Issue seems simple (simple bugs have root causes too)
- You're in a hurry (rushing guarantees rework)
- Manager wants it fixed NOW (systematic is faster than thrashing)

## The Four Phases

You MUST complete each phase before proceeding to the next.

### Phase 1: Root Cause Investigation

**BEFORE attempting ANY fix:**

#### Step 1: Read the Exception TYPE First

In a Standard-compliant system, the exception hierarchy IS your diagnostic tool. The exception type tells you WHO is at fault and WHERE to look before you read a single line of code.

| Exception Type | Who Is At Fault | Where to Look |
|----------------|----------------|---------------|
| **ValidationException** | Caller sent bad data | Check the `Data` dictionary for field names. Open `Service.Validations.{Operation}.cs` for the entity. The validation rule that fired tells you exactly what was wrong. |
| **DependencyValidationException** | External system rejected the input | The data passed validation but the broker's dependency (DB, API) rejected it. Check the inner exception for SQL error codes (2627=duplicate, 547=FK violation, 1205=deadlock). Open `Service.Exceptions.cs` for the mapping. |
| **DependencyException** | Infrastructure problem | The broker could not reach its dependency. DB down, connection timeout, file locked. NOT a code bug — check infrastructure, connection strings, network. |
| **ServiceException** | Unexpected bug in your code | This is the catch-all. An unhandled exception type reached the TryCatch boundary. Read the stack trace. Read the inner exception. This usually means a `NullReferenceException`, `IndexOutOfRangeException`, or logic error in the service code. Add a test. |

**Layer tracing tells you which layer failed.** Exception wrapping creates a diagnostic chain. Read from outside in:

```
StudentOrchestrationDependencyValidationException
  wraps StudentProcessingDependencyValidationException
    wraps StudentDependencyValidationException
      wraps AlreadyExistsStudentException
        wraps SqlException (Number: 2627)
```

Reading this chain:
1. **Orchestration DependencyValidation** — "my dependency reported a validation issue"
2. **Processing DependencyValidation** — same, passed through from Foundation
3. **Foundation DependencyValidation** — the storage broker rejected the data
4. **AlreadyExistsStudent** — specifically, a duplicate key
5. **SQL 2627** — unique constraint violation

The exception type at each layer tells you whether the layer HANDLED or PASSED THROUGH the problem. The innermost exception is the root cause. The outermost type tells the Exposer what HTTP status to return. Consult `standardpowers:exception-mapping` for the complete hierarchy.

#### Step 2: Read Error Messages Carefully

- Don't skip past errors or warnings
- They often contain the exact solution
- Read stack traces completely
- Note line numbers, file paths, error codes
- In Standard systems, check the exception's `Data` dictionary — validation failures list every invalid field

#### Step 3: Reproduce Consistently

- Can you trigger it reliably?
- What are the exact steps?
- Does it happen every time?
- If not reproducible, gather more data, don't guess
- For Standard services: can you reproduce it with a unit test? Set up the mocks to trigger the same condition.

#### Step 4: Check Recent Changes

- What changed that could cause this?
- Git diff, recent commits
- New dependencies, config changes
- Environmental differences
- Did someone add a new validation rule? Change a broker method? Modify an exception mapping?

#### Step 5: Gather Evidence in Multi-Layer Systems

**WHEN system has Broker, Foundation, Processing, Orchestration, Exposer layers:**

**BEFORE proposing fixes, trace through the Standard layers:**

```
For EACH layer boundary:
  - What data enters the layer? (method parameters)
  - What validation fires? (Validations partial)
  - What broker call is made? (Foundation → StorageBroker)
  - What exception mapping applies? (Exceptions partial)
  - What data exits the layer? (return value or exception)

Run once to gather evidence showing WHERE it breaks
THEN analyze evidence to identify failing layer
THEN investigate that specific layer's partials
```

**Standard-specific evidence gathering:**
```
Layer 1: Exposer — what request data arrived?
Layer 2: Orchestration — which Foundation did it call? With what?
Layer 3: Processing — did EnsureExists/Upsert pass?
Layer 4: Foundation — did validation pass? Which broker call?
Layer 5: Broker — what did the DB/API actually do?
```

#### Step 6: Trace Data Flow

**WHEN error is deep in call stack:**

- Where does bad value originate?
- What called this with bad value?
- Keep tracing up until you find the source
- Fix at source, not at symptom
- In Standard systems, trace backward: Exposer received what? Orchestration passed what? Foundation validated what? Broker returned what?

### Phase 2: Pattern Analysis

**Find the pattern before fixing:**

1. **Find Working Examples**
   - Locate similar working code in same codebase
   - Another entity's Foundation Service that handles the same pattern
   - What works that's similar to what's broken?

2. **Compare Against References**
   - If implementing a Standard pattern, read the reference in `references/foundations/` COMPLETELY
   - Don't skim — read every line
   - Understand the pattern fully before applying
   - Check: does your TryCatch match the reference? Does your validation ordering match?

3. **Identify Differences**
   - What's different between working and broken?
   - List every difference, however small
   - Don't assume "that can't matter"
   - Common Standard differences: wrong exception type caught, wrong SQL error code, missing validation rule, wrong catch ordering

4. **Understand Dependencies**
   - What other components does this need?
   - What brokers are injected? Are they mocked correctly in tests?
   - What assumptions does the service make about broker behavior?
   - Is the Florance pattern (2-3 dependencies) being followed, or does the service have too many dependencies?

### Phase 3: Hypothesis and Testing

**Scientific method:**

1. **Form Single Hypothesis**
   - State clearly: "I think X is the root cause because Y"
   - Write it down
   - Be specific, not vague
   - Standard-specific: "The `AlreadyExistsStudentException` is thrown because the unique index on `Email` is violated — the Processing layer's `EnsureExists` calls `Add` without checking `RetrieveAll` first"

2. **Test Minimally**
   - Make the SMALLEST possible change to test hypothesis
   - One variable at a time
   - Don't fix multiple things at once
   - Prefer writing a failing unit test that reproduces the exact condition

3. **Verify Before Continuing**
   - Did it work? Yes, proceed to Phase 4
   - Didn't work? Form NEW hypothesis
   - DON'T add more fixes on top

4. **When You Don't Know**
   - Say "I don't understand X"
   - Don't pretend to know
   - Ask for help
   - Research more

### Phase 4: Implementation

**Fix the root cause, not the symptom:**

1. **Create Failing Test Case**
   - Simplest possible reproduction
   - Use `standardpowers:test-driven-development` for writing proper failing tests
   - For Standard services: write a `[Theory]+[MemberData]` case that triggers the exact condition
   - The test proves the bug exists AND prevents regression
   - MUST have before fixing

2. **Implement Single Fix**
   - Address the root cause identified
   - ONE change at a time
   - No "while I'm here" improvements
   - No bundled refactoring
   - Consult `standardpowers:exception-mapping` if the fix involves exception handling changes

3. **Verify Fix**
   - Test passes now?
   - No other tests broken?
   - Issue actually resolved?
   - Run the full test suite for the entity, not just the new test

4. **If Fix Doesn't Work**
   - STOP
   - Count: How many fixes have you tried?
   - If fewer than 3: Return to Phase 1, re-analyze with new information
   - **If 3 or more: STOP and question the architecture (step 5 below)**
   - DON'T attempt Fix 4 without architectural discussion

5. **If 3+ Fixes Failed: Question Architecture**

   **Pattern indicating architectural problem:**
   - Each fix reveals new shared state/coupling/problem in different place
   - Fixes require "massive refactoring" to implement
   - Each fix creates new symptoms elsewhere
   - Exception keeps wrapping through multiple layers in unexpected ways
   - The Florance pattern is violated (too many dependencies)

   **STOP and question fundamentals:**
   - Is this entity at the right layer? (Consult `standardpowers:layer-navigation`)
   - Is the service decomposition correct? Should this be split?
   - Does this need a Processing layer that doesn't exist?
   - Are we fighting against The Standard instead of using it?
   - Should we refactor architecture vs. continue fixing symptoms?

   **Discuss with the user before attempting more fixes.**

   This is NOT a failed hypothesis — this is a wrong architecture.

## Red Flags — STOP and Follow Process

If you catch yourself thinking:

| Red Flag | What You Should Do |
|----------|-------------------|
| "Quick fix for now, investigate later" | STOP. Phase 1 first. |
| "Just try changing X and see if it works" | STOP. Form hypothesis with evidence. |
| "Add multiple changes, run tests" | STOP. One change at a time. |
| "Skip the test, I'll manually verify" | STOP. Write the failing test. |
| "It's probably X, let me fix that" | STOP. "Probably" is not root cause. |
| "I don't fully understand but this might work" | STOP. Understanding IS the goal. |
| "Pattern says X but I'll adapt it differently" | STOP. Read the reference completely. |
| "Here are the main problems: [lists fixes without investigation]" | STOP. You skipped Phase 1 entirely. |
| "One more fix attempt" (when already tried 2+) | STOP. Question the architecture. |
| "Each fix reveals new problem in different place" | STOP. This is architectural rot. |
| "The exception type doesn't matter, just catch Exception" | STOP. The hierarchy IS the diagnostic tool. |
| "Just wrap it in another try/catch" | STOP. TryCatch belongs in exactly one place per service. |

**ALL of these mean: STOP. Return to Phase 1.**

**If 3+ fixes failed:** Question the architecture (see Phase 4 step 5).

## Common Rationalizations

| Excuse | Reality |
|--------|---------|
| "Issue is simple, don't need process" | Simple issues have root causes too. Process is fast for simple bugs. |
| "Emergency, no time for process" | Systematic debugging is FASTER than guess-and-check thrashing. |
| "Just try this first, then investigate" | First fix sets the pattern. Do it right from the start. |
| "I'll write test after confirming fix works" | Untested fixes don't stick. Test first proves it. |
| "Multiple fixes at once saves time" | Can't isolate what worked. Causes new bugs. |
| "Reference too long, I'll adapt the pattern" | Partial understanding guarantees bugs. Read it completely. |
| "I see the problem, let me fix it" | Seeing symptoms is not understanding root cause. |
| "One more fix attempt" (after 2+ failures) | 3+ failures = architectural problem. Question pattern, don't fix again. |
| "The exception hierarchy is overkill for this" | The hierarchy exists so you can trace failures through layers. Skip it and you lose diagnostics. |
| "I'll just catch a broader exception type" | Broader catches hide bugs. The Standard's specificity is intentional. |

## Standard-Specific Debugging Checklist

When the bug is in a Standard-compliant service, check these in order:

- [ ] Read the exception type — which of the four categories? (Validation, DependencyValidation, Dependency, Service)
- [ ] Read the inner exception chain — trace through every layer
- [ ] Check the `Data` dictionary on ValidationExceptions — which fields failed?
- [ ] Check SQL error codes on DependencyValidation — 2627? 547? 1205?
- [ ] Open the entity's `Service.Exceptions.cs` — is the catch ordering correct? (most specific first)
- [ ] Open the entity's `Service.Validations.{Operation}.cs` — is the validation rule correct?
- [ ] Check the Broker partial — is it doing pure pass-through? (no logic allowed)
- [ ] Check mock setup in tests — does the mock reproduce the exact broker behavior?
- [ ] Check the Florance pattern — does the Orchestration have 2-3 dependencies? (not more)
- [ ] Check flow direction — is any layer calling upward or sideways?

## Quick Reference

| Phase | Key Activities | Success Criteria |
|-------|---------------|------------------|
| **1. Root Cause** | Read exception type, trace layers, reproduce, check changes, gather evidence | Understand WHAT failed, WHERE in the layer stack, and WHY |
| **2. Pattern** | Find working examples, compare against references | Identify specific differences |
| **3. Hypothesis** | Form theory, test minimally | Confirmed or new hypothesis |
| **4. Implementation** | Create failing test, fix, verify | Bug resolved, tests pass, no regressions |

## When Process Reveals "No Root Cause"

If systematic investigation reveals issue is truly environmental, timing-dependent, or external:

1. You've completed the process
2. Document what you investigated
3. Implement appropriate handling (retry, timeout, error message)
4. Add monitoring/logging for future investigation via `ILoggingBroker`

**But:** 95% of "no root cause" cases are incomplete investigation.

## Related Skills

- **`standardpowers:exception-mapping`** — Complete exception hierarchy, TryCatch pattern, SQL error code mapping
- **`standardpowers:test-driven-development`** — For creating failing test case (Phase 4, Step 1)
- **`standardpowers:layer-navigation`** — When questioning which layer code belongs in (Phase 4, Step 5)
- **`standardpowers:verification-before-completion`** — Verify fix worked before claiming success

## Real-World Impact

From debugging sessions:
- Systematic approach: 15-30 minutes to fix
- Random fixes approach: 2-3 hours of thrashing
- First-time fix rate: 95% vs 40%
- New bugs introduced: Near zero vs common
