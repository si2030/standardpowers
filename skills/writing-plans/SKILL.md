---
name: writing-plans
description: Use when you have a spec or requirements for a multi-step task in a Standard-compliant project, before touching code
---

# Writing Plans — The Standard Way

## Overview

Write comprehensive Standard-layered implementation plans assuming the engineer has zero context for the codebase and The Standard. Document everything they need to know: which files to create for each task, complete code, testing, how to verify. Give them the whole plan as bite-sized tasks. Entity-centric. Bottom-up. TDD. Front-end first.

Assume they are a skilled C# developer, but know almost nothing about The Standard's architecture, naming conventions, or testing patterns. Assume they don't know good test design very well.

**Announce at start:** "I'm using the writing-plans skill to create the Standard-layered implementation plan."

**Context:** This should be run in a dedicated worktree when possible (created by brainstorming skill).

**Save plans to:** `docs/superpowers/plans/YYYY-MM-DD-<feature-name>.md`
- (User preferences for plan location override this default)

## Scope Check

If the spec covers multiple independent subsystems, it should have been broken into sub-project specs during brainstorming. If it wasn't, suggest breaking this into separate plans — one per subsystem. Each plan should produce working, testable software on its own.

## Plan Structure — Front-End First

The Standard builds bottom-up (Brokers first, then Services, then Exposers), but users need to SEE what they're building early. The plan structure uses a front-end-first approach: build the UI with stub data, verify it visually, then build the real back-end underneath.

```
Phase 1: Solution scaffold (projects, namespaces, shared config)
Phase 2: Front-end (Blazor pages, forms, navigation — stub data) + REVIEW GATE
Phase 3: Spec confirmation (visual check against running front-end — every page, form, field, dropdown)
Phase 4: Shared infrastructure (Support Brokers, StorageBroker base, DbContext, exception base classes)
Phase 5-N: Entities (bottom-up, per entity):
  - Models (anemic)
  - Exception classes (full hierarchy — all 11 classes)
  - Broker partial + interface partial
  - Foundation Service (main + TryCatch + Validations per CRUD)
  - Foundation Tests (setup + Logic + Validations + Exceptions + MemberData)
  - Processing Service + Tests (if needed)
  - REVIEW GATE (dual reviewers: spec fidelity + standard compliance)
Phase N+1: Wire front-end to real services (replace stubs with DI)
Phase N+2: Live verification (MCP or manual, field-level CRUD round-trip per entity)
           FINAL REVIEW GATE
```

### Phase Ordering Rules

1. **Solution scaffold first** — projects, namespaces, shared config, NuGet packages
2. **Front-end second** — Blazor pages with stub/mock data so the user can see the UI
3. **Spec confirmation third** — Run the app, compare every page/form/field against the spec
4. **Shared infrastructure fourth** — Support Brokers, StorageBroker base class with generic methods, DbContext, exception base classes
5. **Entities bottom-up** — Entities with NO dependencies on other entities first. Entities that depend on earlier entities after.
6. **Wire front-end last** — Replace stub data with real service calls via DI
7. **Live verification last** — End-to-end round-trip testing

### Bottom-Up Entity Ordering

Entities are built in dependency order. An entity that has a foreign key to another entity MUST come after that entity.

```
Example dependency graph:
  Department (no dependencies) ← build first
  Course (depends on Department) ← build second
  Student (no dependencies) ← build in parallel with Department
  Enrollment (depends on Student + Course) ← build last
```

**Independent entities are marked as parallelisable.** If Student and Department have no dependencies on each other, mark them as `[PARALLELISABLE]` — subagents can build them simultaneously.

### Entity Phase Structure

Each entity phase follows the same internal structure. TDD means tests are written FIRST within each step.

```
Entity: {Entity} [PARALLELISABLE if no dependencies / or depends on: {Other}]

Step 1: Anemic Model
  - Create Models/{Entity}s/{Entity}.cs
  - Every property from spec, no annotations, no logic

Step 2: Exception Classes (all 11)
  - Create Models/{Entity}s/Exceptions/Null{Entity}Exception.cs
  - Create Models/{Entity}s/Exceptions/Invalid{Entity}Exception.cs
  - Create Models/{Entity}s/Exceptions/NotFound{Entity}Exception.cs
  - Create Models/{Entity}s/Exceptions/AlreadyExists{Entity}Exception.cs
  - Create Models/{Entity}s/Exceptions/Locked{Entity}Exception.cs
  - Create Models/{Entity}s/Exceptions/FailedStorage{Entity}Exception.cs
  - Create Models/{Entity}s/Exceptions/Failed{Entity}ServiceException.cs
  - Create Models/{Entity}s/Exceptions/{Entity}ValidationException.cs
  - Create Models/{Entity}s/Exceptions/{Entity}DependencyException.cs
  - Create Models/{Entity}s/Exceptions/{Entity}DependencyValidationException.cs
  - Create Models/{Entity}s/Exceptions/{Entity}ServiceException.cs

Step 3: Broker Partial + Interface Partial
  - Create Brokers/Storages/StorageBroker.{Entity}s.cs
  - Create Brokers/Storages/IStorageBroker.{Entity}s.cs

Step 4: Foundation Service Interface
  - Create Services/Foundations/{Entity}s/I{Entity}Service.cs

Step 5: Foundation Service Main File
  - Create Services/Foundations/{Entity}s/{Entity}Service.cs
  - DI constructor, TryCatch-wrapped method stubs

Step 6: Foundation Service Exceptions (FULLY GENERATED)
  - Create Services/Foundations/{Entity}s/{Entity}Service.Exceptions.cs
  - Complete TryCatch delegate, all catch blocks, SQL error mapping

Step 7: Foundation Service Validations Helper (FULLY GENERATED)
  - Create Services/Foundations/{Entity}s/{Entity}Service.Validations.cs
  - ProcessValidations, IsInvalid overloads, IsNotSame, IsNotRecent

Step 8: Test Setup (FULLY GENERATED)
  - Create Tests.Unit/Services/Foundations/{Entity}s/{Entity}ServiceTests.cs
  - Mocks, fakers, utilities, comparison helpers

Step 9: TDD — Add Operation
  9a. Write Logic test: {Entity}ServiceTests.Logic.Add.cs [Fact] — RED
  9b. Implement Add in main service file — GREEN
  9c. Write Validation tests: {Entity}ServiceTests.Validations.Add.cs [Theory] — RED
  9d. Implement ValidateOnAdd: {Entity}Service.Validations.Add.cs — GREEN
  9e. Write Exception tests: {Entity}ServiceTests.Exceptions.Add.cs [Theory] — RED
  9f. Verify exception mapping covers Add scenarios — GREEN
  9g. Write MemberData: {Entity}ServiceTests.Validations.MemberData.cs (Add section)
  9h. Write MemberData: {Entity}ServiceTests.Exceptions.MemberData.cs (Add section)
  9i. Run all tests — ALL PASS
  9j. Commit

Step 10: TDD — RetrieveById Operation
  [Same 9a-9j pattern]

Step 11: TDD — RetrieveAll Operation
  [Same pattern, no validation tests needed for parameterless]

Step 12: TDD — Modify Operation
  [Same 9a-9j pattern]

Step 13: TDD — Remove Operation
  [Same 9a-9j pattern]

Step 14: REVIEW GATE
  - Dual reviewers: spec fidelity + standard compliance
  - Both must pass before proceeding to next entity
```

## Plan Document Header

**Every plan MUST start with this header:**

```markdown
# [Feature Name] Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use standardpowers:subagent-driven-development (recommended) or standardpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** [One sentence describing what this builds]

**Architecture:** [The Standard — Brokers, Foundation Services, Processing (if needed), Orchestration (if needed), Blazor Exposers]

**Tech Stack:** C#/.NET 9, Blazor Server, EF Core, SQLite/SQL Server, xUnit, Moq, FluentAssertions, Tynamix.ObjectFiller, Force.DeepCloner, Xeptions

**Entity Build Order:** [Ordered list with dependency notes and parallelisable markers]

---
```

## Task Structure

````markdown
### Task N: [Entity] — [Step Description]

**Files:**
- Create: `{Project}/Models/{Entity}s/{Entity}.cs`
- Create: `{Project}/Models/{Entity}s/Exceptions/Invalid{Entity}Exception.cs`
- Test: `{Project}.Tests.Unit/Services/Foundations/{Entity}s/{Entity}ServiceTests.Logic.Add.cs`

- [ ] **Step 1: Write the failing test**

```csharp
// {Entity}ServiceTests.Logic.Add.cs
namespace {Namespace}.Tests.Unit.Services.Foundations.{Entity}s
{
    public partial class {Entity}ServiceTests
    {
        [Fact]
        public async Task ShouldAdd{Entity}Async()
        {
            // given
            {Entity} random{Entity} = CreateRandom{Entity}();
            {Entity} input{Entity} = random{Entity};
            {Entity} storage{Entity} = input{Entity};
            {Entity} expected{Entity} = storage{Entity}.DeepClone();

            this.dateTimeBrokerMock.Setup(broker =>
                broker.GetCurrentDateTime())
                    .Returns(DateTimeOffset.UtcNow);

            this.storageBrokerMock.Setup(broker =>
                broker.Insert{Entity}Async(input{Entity}))
                    .ReturnsAsync(storage{Entity});

            // when
            {Entity} actual{Entity} =
                await this.{entity}Service.Add{Entity}Async(input{Entity});

            // then
            actual{Entity}.Should().BeEquivalentTo(expected{Entity});

            this.dateTimeBrokerMock.Verify(broker =>
                broker.GetCurrentDateTime(), Times.Once);

            this.storageBrokerMock.Verify(broker =>
                broker.Insert{Entity}Async(input{Entity}), Times.Once);

            this.storageBrokerMock.VerifyNoOtherCalls();
            this.dateTimeBrokerMock.VerifyNoOtherCalls();
            this.loggingBrokerMock.VerifyNoOtherCalls();
        }
    }
}
```

- [ ] **Step 2: Run test to verify it fails**

Run: `dotnet test --filter "ShouldAdd{Entity}Async"`
Expected: FAIL with `NotImplementedException`

- [ ] **Step 3: Implement minimal code to pass**

```csharp
// In {Entity}Service.cs, replace the Add method body:
public ValueTask<{Entity}> Add{Entity}Async({Entity} {entity}) =>
TryCatch(async () =>
{
    ValidateOnAdd({entity});

    return await this.storageBroker.Insert{Entity}Async({entity});
});
```

- [ ] **Step 4: Run test to verify it passes**

Run: `dotnet test --filter "ShouldAdd{Entity}Async"`
Expected: PASS

- [ ] **Step 5: Commit**

```bash
git add .
git commit -m "feat({entity}): add Add{Entity}Async with logic test"
```
````

## File Naming — Dot-Notation

All files use Standard dot-notation naming. The plan names every file explicitly.

```
Services/Foundations/Students/
  StudentService.cs                        — Main: DI, constructor, public methods
  StudentService.Exceptions.cs             — TryCatch boundary
  StudentService.Validations.cs            — ProcessValidations engine + IsInvalid helpers
  StudentService.Validations.Add.cs        — ValidateOnAdd
  StudentService.Validations.Modify.cs     — ValidateOnModify
  StudentService.Validations.Retrieve.cs   — ValidateOnRetrieve
  StudentService.Validations.Remove.cs     — ValidateOnRemove

Tests.Unit/Services/Foundations/Students/
  StudentServiceTests.cs                   — Setup: mocks, fakers, utilities
  StudentServiceTests.Logic.Add.cs         — [Fact] happy path
  StudentServiceTests.Logic.Modify.cs
  StudentServiceTests.Logic.Remove.cs
  StudentServiceTests.Logic.RetrieveAll.cs
  StudentServiceTests.Logic.RetrieveById.cs
  StudentServiceTests.Validations.Add.cs   — [Theory]+[MemberData]
  StudentServiceTests.Validations.Modify.cs
  StudentServiceTests.Validations.Remove.cs
  StudentServiceTests.Validations.Retrieve.cs
  StudentServiceTests.Exceptions.Add.cs    — [Theory]+[MemberData]
  StudentServiceTests.Exceptions.Modify.cs
  StudentServiceTests.Exceptions.Remove.cs
  StudentServiceTests.Exceptions.RetrieveAll.cs
  StudentServiceTests.Exceptions.RetrieveById.cs
  StudentServiceTests.Exceptions.MemberData.cs
  StudentServiceTests.Validations.MemberData.cs
  StudentServiceTests.Exceptions.SqlExceptionGenerator.cs
```

## No Placeholders

Every step must contain the actual content an engineer needs. These are **plan failures** — never write them:
- "TBD", "TODO", "implement later", "fill in details"
- "Add appropriate error handling" / "add validation" / "handle edge cases"
- "Write tests for the above" (without actual test code)
- "Similar to Task N" (repeat the code — the engineer may be reading tasks out of order)
- Steps that describe what to do without showing how (code blocks required for code steps)
- References to types, functions, or methods not defined in any task
- "See entity-scaffolding for the pattern" (include the actual code)
- "Standard exception classes" without listing all 11
- "Add appropriate MemberData" without the actual yield return lines

**Every step has exact file paths and complete content.** If a step creates a file, the complete file content is in the step. If a step modifies a file, the exact change is shown.

## Review Gates

Review gates are checkpoints where work pauses for quality verification.

**Phase 2 Review Gate (Front-End):**
> "Front-end stub is complete. Run the app and visually verify: every page loads, every form has the correct fields, every dropdown has the correct options, navigation works between pages. Compare against the design spec section by section."

**Per-Entity Review Gate:**
> "Entity {Entity} is complete. Dispatch dual reviewers:
> 1. Spec Fidelity Reviewer — check every property, validation rule, and operation against the design spec
> 2. Standard Compliance Reviewer — check naming conventions, TryCatch pattern, validation ordering, exception hierarchy, test patterns
> Both must pass before proceeding to the next entity."

**Final Review Gate:**
> "All entities wired to front-end. Run full test suite. Perform field-level CRUD round-trip per entity via the running app. Verify every form creates, reads, updates, deletes correctly."

## Self-Review

After writing the complete plan, look at the spec with fresh eyes and check the plan against it. This is a checklist you run yourself — not a subagent dispatch.

**1. Spec coverage:** Skim each section/requirement in the spec. Can you point to a task that implements it? List any gaps.

**2. Placeholder scan:** Search your plan for red flags — any of the patterns from the "No Placeholders" section above. Fix them.

**3. Type consistency:** Do the types, method signatures, and property names you used in later tasks match what you defined in earlier tasks? A service called `AddStudentAsync` in Task 3 but `RegisterStudentAsync` in Task 7 is a bug.

**4. Entity ordering:** Are entities in correct dependency order? Does any entity reference another entity that hasn't been built yet?

**5. Parallelisation marks:** Are independent entities correctly marked as `[PARALLELISABLE]`? Are dependent entities correctly marked with their dependencies?

**6. File path consistency:** Do all file paths follow dot-notation? Do they match the solution structure from Phase 1?

**7. Test completeness:** Does every entity have Logic + Validations + Exceptions tests for every CRUD operation? Are MemberData providers present?

If you find issues, fix them inline. No need to re-review — just fix and move on. If you find a spec requirement with no task, add the task.

## Key Differences from Generic Plans

| Generic Plan | Standard Plan |
|-------------|--------------|
| Feature-centric tasks | Entity-centric tasks |
| Top-down (controllers first) | Front-end first, then bottom-up (Brokers, Foundation, Processing, Orchestration) |
| Tests at the end | Tests FIRST within each entity step (TDD) |
| Review at the end | Review gate per entity + final review |
| "Add error handling" | Complete exception hierarchy with all 11 classes, TryCatch, SQL error mapping |
| "Add validation" | ProcessValidations with explicit rules per property per CRUD operation |
| Arbitrary file structure | Strict dot-notation: `Service.Validations.Add.cs` |
| One big implementation phase | Per-entity phases with explicit parallelisation marks |

## Execution Handoff

After saving the plan, offer execution choice:

**"Plan complete and saved to `docs/superpowers/plans/<filename>.md`. Two execution options:**

**1. Subagent-Driven (recommended)** — I dispatch a fresh subagent per task, review between tasks, fast iteration

**2. Inline Execution** — Execute tasks in this session using executing-plans, batch execution with checkpoints

**Which approach?"**

**If Subagent-Driven chosen:**
- **REQUIRED SUB-SKILL:** Use `standardpowers:subagent-driven-development`
- Fresh subagent per task + two-stage review

**If Inline Execution chosen:**
- **REQUIRED SUB-SKILL:** Use `standardpowers:executing-plans`
- Batch execution with checkpoints for review

## Remember

- Exact file paths always — dot-notation naming
- Complete code in every step — if a step changes code, show the code
- Exact commands with expected output
- Entity-centric, bottom-up ordering
- TDD within each entity (tests first)
- Review gate per entity (dual reviewers)
- Independent entities marked `[PARALLELISABLE]`
- No placeholders — every step has exact file paths and content
- Front-end first so the user can see what they're building
