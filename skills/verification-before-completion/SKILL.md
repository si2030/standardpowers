---
name: verification-before-completion
description: Use when about to claim any entity, phase, or feature is complete — requires running every verification command and confirming output before making any success claims; evidence before assertions always
---

# Verification Before Completion

## Overview

Claiming work is complete without verification is dishonesty, not efficiency.

**Core principle:** Evidence before claims, always.

**Violating the letter of this rule is violating the spirit of this rule.**

## The Iron Law

```
NO COMPLETION CLAIMS WITHOUT FRESH VERIFICATION EVIDENCE
```

If you have not run the verification command in this message, you cannot claim it passes. "Should pass" is not evidence. "Confident it works" is not evidence.

## The Standard Verification Checklist

Every item MUST be actually verified — run the command, read the output, confirm the result. Checking a box without evidence is lying.

### Build and Tests

- [ ] **All tests pass** — run test command, see output: 0 failures
  ```bash
  dotnet test {TestProject}.csproj
  ```
  Read the output. Count failures. "0 failed" or do not claim they pass.

- [ ] **Build succeeds with zero warnings** — run build, see output
  ```bash
  dotnet build {Project}.csproj
  ```
  Check for warnings, not just errors. Zero warnings means zero warnings.

### Exception Handling

- [ ] **Every public method wrapped in TryCatch** — verify by reading each service file
  ```
  Grep for public methods in service files.
  Verify each one has TryCatch wrapping.
  Any naked public method = not done.
  ```

- [ ] **Exception mapping covers all caught types** — read the Exceptions.cs partial
  ```
  Verify: InvalidException, NotFoundException caught.
  Verify: DbUpdateConcurrencyException caught.
  Verify: DbUpdateException caught with SQL number switch.
  Verify: Raw SqlException caught.
  Verify: Catch-all Exception caught.
  Any missing catch = not done.
  ```

### Validation

- [ ] **ProcessValidations used** — not ad-hoc if/throw for field validation
  ```
  Grep for "throw new Invalid" in validation files.
  If found outside ProcessValidations pattern, it is wrong.
  Only null circuit-break uses direct throw.
  ```

- [ ] **Validation order: structural, logical, external**
  ```
  Read each ValidateOn{Operation} method.
  Null check first (circuit-break).
  Then field validation (IsInvalid for Guid, string, DateTimeOffset).
  Then logical checks (date ranges, status transitions).
  Then storage checks (NotFound after broker call).
  ```

### Architecture Compliance

- [ ] **Broker has zero business logic** — grep for if/switch/while in broker partials
  ```
  Read StorageBroker.{Entity}s.cs.
  Any conditional logic = violation.
  ```

- [ ] **Foundation Service: one storage broker call per public method**
  ```
  Read each public method body.
  Count calls to this.storageBroker.*.
  More than one storage call in a single method = needs Processing.
  (Support broker calls — dateTimeBroker, loggingBroker — do not count.)
  ```

- [ ] **Processing Service (if exists): exactly one Foundation dependency**
  ```
  Read constructor.
  Count I{Entity}Service injections.
  More than one entity Foundation = violation.
  (Support brokers are allowed in addition.)
  ```

- [ ] **Orchestration (if exists): Two-Three Florance pattern**
  ```
  Read constructor.
  Count service dependencies.
  Fewer than 2 or more than 3 = Florance violation.
  ```

### Models and Structure

- [ ] **Models are anemic** — no logic, no constructors, no annotations
  ```
  Read the model file.
  Any method, any [Required], any explicit constructor = violation.
  ```

- [ ] **Partial class files follow dot-notation naming**
  ```
  List files in service directory.
  Every file should be {Entity}Service.{Category}.cs or {Entity}Service.{Category}.{Sub}.cs.
  Max 2 dot-levels.
  ```

- [ ] **No file exceeds ~200 LOC**
  ```
  wc -l on each file.
  Exception: single unavoidable method (large TryCatch, MemberData provider with many cases).
  ```

### Test Quality

- [ ] **VerifyNoOtherCalls() on every mock in every test**
  ```
  Grep for VerifyNoOtherCalls in test files.
  Count occurrences vs number of test methods.
  Every test method must verify all three mocks: storage, dateTime, logging.
  ```

- [ ] **All Theory tests use MemberData (no InlineData)**
  ```
  Grep for InlineData in test files.
  Any InlineData = violation. Use MemberData in dedicated provider files.
  ```

- [ ] **Both reviewer agents passed** — from `standardpowers:requesting-code-review`
  ```
  Confirm: Spec Fidelity Reviewer said PASS.
  Confirm: Standard Compliance Reviewer said PASS.
  Both passed in the same review round (not from different rounds).
  ```

## MCP Live Verification Checkpoint

If an MCP browser is available for testing the running application:

```
Is MCP browser available?
  YES → Start the app, navigate to every page for this entity, verify:

  - [ ] List page shows correct columns matching entity properties
  - [ ] Create form has all fields matching entity properties
  - [ ] Each field type renders correctly (text, dropdown, date, checkbox, number)
  - [ ] CRUD round-trip:
        Create entity → verify appears in DB → read back on list page →
        update a field → verify change in DB → delete → verify gone from DB
  - [ ] Required field validation errors display correctly
        (leave required fields empty, submit, see error messages)
  - [ ] FK dropdowns populated correctly
        (if entity has foreign keys, verify dropdown shows related entities)

  NO → Manual verification with user:
  - Report what was verified programmatically (tests, build, grep results)
  - List what requires manual browser verification
  - Ask user to verify UI items
```

## Common Failures

| Claim | Requires | Not Sufficient |
|-------|----------|----------------|
| "Tests pass" | Test command output: 0 failures | Previous run, "should pass", "confident" |
| "Build clean" | Build output: 0 errors AND 0 warnings | Just "no errors" (warnings count) |
| "Standard compliant" | Each checklist item verified with evidence | "I followed the patterns" |
| "Entity complete" | All checklist items checked + both reviewers passed | Tests passing alone |
| "Exception handling complete" | Every catch block verified in Exceptions.cs | "I generated the TryCatch" |
| "Validations correct" | Each validation method read + order verified | "I used ProcessValidations" |
| "Ready to merge" | Full checklist + both reviewers + build + tests | Any subset of the above |

## Red Flags — STOP

If you catch yourself thinking any of these, STOP and run the verification:

- Using "should", "probably", "seems to", "looks correct"
- Expressing satisfaction before verification ("Done!", "Complete!", "All good!")
- About to commit/push/PR without running the checklist
- Trusting that generated code is correct without reading it
- Relying on one reviewer passing to skip the other
- Thinking "just this once" or "this entity is simple enough"
- Tired and wanting to move to the next entity

## Rationalization Prevention

| Excuse | Reality |
|--------|---------|
| "Should work now" | RUN the verification. |
| "I'm confident" | Confidence is not evidence. |
| "Just this once" | No exceptions. |
| "Tests passed" | Tests are one item on a 16-item checklist. |
| "Both reviewers passed" | Reviewers are two items on a 16-item checklist. |
| "The scaffold was generated correctly" | Generated code still needs verification. |
| "I followed the patterns exactly" | Patterns can be followed incorrectly. Verify. |
| "This entity is simple" | Simple entities have fewer tests but same checklist. |
| "I'm tired" | Exhaustion is not an excuse. Run the checklist. |
| "Partial check is enough" | Partial proves nothing about unchecked items. |
| "Agent said success" | Verify independently. |
| "Different words so rule doesn't apply" | Spirit over letter. Any claim of success requires evidence. |

## Key Patterns

**Tests:**
```
RUN:    dotnet test Tests.Unit.csproj
SEE:    Passed: 47, Failed: 0
CLAIM:  "All 47 tests pass"

NEVER:  "Should pass now" / "Looks correct" / "I'm confident"
```

**Build:**
```
RUN:    dotnet build Project.csproj
SEE:    Build succeeded. 0 Warning(s). 0 Error(s).
CLAIM:  "Build succeeds with zero warnings"

NEVER:  "Tests passed so build must be clean"
```

**Architecture:**
```
READ:   StorageBroker.{Entity}s.cs
VERIFY: No if/switch/while statements
CLAIM:  "Broker has zero business logic — verified by reading file"

NEVER:  "I generated it from the scaffold so it must be clean"
```

**Requirements:**
```
READ:   Design spec for this entity
CHECK:  Each requirement line against implemented code
CLAIM:  "All 7 spec requirements implemented — verified line by line"

NEVER:  "Tests pass, entity complete"
```

**Agent delegation:**
```
RECEIVE: Agent reports PASS
VERIFY:  Read the agent's actual findings, check they reviewed the right files
CLAIM:   "Both reviewers passed — spec fidelity confirmed all requirements, standard compliance confirmed all rules"

NEVER:   Trust agent report without reading it
```

## When to Apply

**ALWAYS before:**
- ANY claim of completion, success, or readiness
- ANY positive statement about work state
- Committing, PR creation, task completion
- Moving to next entity or next phase
- Claiming review passed
- Reporting to user that work is done

## The Bottom Line

**No shortcuts for verification.**

Run the command. Read the output. Check the checklist. THEN claim the result.

Sixteen items. Every one verified. Every entity. Every time.

This is non-negotiable.
