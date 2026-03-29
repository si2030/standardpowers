---
name: test-driven-development
description: Use when implementing any entity, feature, or bugfix in a Standard project — before writing any implementation code
---

# Test-Driven Development — The Standard Way

## Overview

Write the test first. Watch it fail. Write minimal code to pass.

**Core principle:** If you didn't watch the test fail, you don't know if it tests the right thing.

**Violating the letter of the rules is violating the spirit of the rules.**

## The Iron Law

```
NO PRODUCTION CODE WITHOUT A FAILING TEST FIRST
```

Write code before the test? Delete it. Start over.

**No exceptions:**
- Don't keep it as "reference"
- Don't "adapt" it while writing tests
- Don't look at it
- Delete means delete

Implement fresh from tests. Period.

## Standard TDD Cycle — Per Entity, Per CRUD Operation

For each entity scaffolded via `standardpowers:entity-scaffolding`:

```dot
digraph tdd_standard {
    rankdir=TB;

    subgraph cluster_per_operation {
        label="Per CRUD Operation (Add, Retrieve, Modify, Remove, RetrieveAll)";

        logic_red [label="1. LOGIC TEST [Fact]\nWrite happy path test\nRED: NotImplementedException", shape=box, style=filled, fillcolor="#ffcccc"];
        logic_green [label="GREEN: Implement method body\n+ broker call", shape=box, style=filled, fillcolor="#ccffcc"];
        logic_verify [label="Verify: test passes\nVerifyNoOtherCalls passes", shape=diamond];

        val_red [label="2. VALIDATION TESTS [Theory+MemberData]\nWrite null/invalid/audit tests\nRED: no validation logic", shape=box, style=filled, fillcolor="#ffcccc"];
        val_green [label="GREEN: Implement Validations.{Op}.cs\nProcessValidations with rules", shape=box, style=filled, fillcolor="#ccffcc"];
        val_verify [label="Verify: all theory cases pass", shape=diamond];

        exc_red [label="3. EXCEPTION TESTS [Theory+MemberData]\nWrite SQL error/dependency tests\nRED: TryCatch incomplete", shape=box, style=filled, fillcolor="#ffcccc"];
        exc_green [label="GREEN: Complete exception mapping\nin Exceptions.cs", shape=box, style=filled, fillcolor="#ccffcc"];
        exc_verify [label="Verify: all theory cases pass", shape=diamond];

        refactor [label="4. REFACTOR\nClean up, check file sizes\n< 200 LOC per partial", shape=box, style=filled, fillcolor="#ccccff"];

        logic_red -> logic_green;
        logic_green -> logic_verify;
        logic_verify -> val_red [label="pass"];
        val_red -> val_green;
        val_green -> val_verify;
        val_verify -> exc_red [label="pass"];
        exc_red -> exc_green;
        exc_green -> exc_verify;
        exc_verify -> refactor [label="pass"];
    }

    next [label="Next CRUD operation\nor next entity", shape=ellipse];
    refactor -> next;
}
```

**The order matters.** Logic first — get the happy path working. Validations second — protect from bad input. Exceptions third — handle dependency failures. This is The Standard's prescribed order.

## Test Types

### Logic Tests — `[Fact]`

ONE test per CRUD operation. The happy path. Uses `[Fact]` because there is genuinely one scenario.

```csharp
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
```

### Validation Tests — `[Theory]` + `[MemberData]`

Multiple invalid input scenarios via MemberData. ONE test method handles many cases.

```csharp
[Theory]
[MemberData(nameof(InvalidAddParameters))]
public async Task ShouldThrowValidationExceptionOnAddWhen{Entity}IsInvalidAndLogItAsync(
    Guid id, string name, string email)
{
    // given
    var invalid{Entity} = new {Entity}
    {
        Id = id,
        Name = name,
        Email = email
    };

    var invalid{Entity}Exception = new Invalid{Entity}Exception();

    // Build expected errors based on which parameters are invalid
    if (id != Guid.Empty)
        invalid{Entity}Exception.UpsertDataList(
            nameof({Entity}.Id), "Id must be empty for new registration");

    if (string.IsNullOrWhiteSpace(name))
        invalid{Entity}Exception.UpsertDataList(
            nameof({Entity}.Name), "Text is required");

    // ... etc for each property

    var expected{Entity}ValidationException =
        new {Entity}ValidationException(invalid{Entity}Exception);

    // when
    ValueTask<{Entity}> add{Entity}Task =
        this.{entity}Service.Add{Entity}Async(invalid{Entity});

    // then
    await Assert.ThrowsAsync<{Entity}ValidationException>(() =>
        add{Entity}Task.AsTask());

    this.loggingBrokerMock.Verify(broker =>
        broker.LogError(It.Is(SameValidationExceptionAs(
            expected{Entity}ValidationException))), Times.Once);

    this.storageBrokerMock.VerifyNoOtherCalls();
    this.dateTimeBrokerMock.VerifyNoOtherCalls();
    this.loggingBrokerMock.VerifyNoOtherCalls();
}
```

### Exception Tests — `[Theory]` + `[MemberData]`

Multiple SQL error codes and exception types via MemberData.

```csharp
[Theory]
[MemberData(nameof(SqlExceptionAddTestData))]
public async Task ShouldThrowDependencyExceptionOnAddIfSqlExceptionOccursAsync(
    int errorCode, string expectedKey, string expectedValue)
{
    // given
    {Entity} random{Entity} = CreateRandom{Entity}();
    SqlException sqlException = CreateSqlException(errorCode, "SQL error");

    this.dateTimeBrokerMock.Setup(broker =>
        broker.GetCurrentDateTime())
            .Returns(DateTimeOffset.UtcNow);

    this.storageBrokerMock.Setup(broker =>
        broker.Insert{Entity}Async(It.IsAny<{Entity}>()))
            .ThrowsAsync(sqlException);

    // when
    ValueTask<{Entity}> add{Entity}Task =
        this.{entity}Service.Add{Entity}Async(random{Entity});

    // then
    await Assert.ThrowsAsync<{Entity}DependencyException>(() =>
        add{Entity}Task.AsTask());

    this.storageBrokerMock.Verify(broker =>
        broker.Insert{Entity}Async(It.IsAny<{Entity}>()), Times.Once);

    this.dateTimeBrokerMock.Verify(broker =>
        broker.GetCurrentDateTime(), Times.Once);

    this.loggingBrokerMock.Verify(broker =>
        broker.LogCritical(It.IsAny<Exception>()), Times.Once);

    this.storageBrokerMock.VerifyNoOtherCalls();
    this.dateTimeBrokerMock.VerifyNoOtherCalls();
    this.loggingBrokerMock.VerifyNoOtherCalls();
}
```

## MemberData Organisation

MemberData providers live in dedicated partial class files — NOT inline with tests:

- `{Entity}ServiceTests.Exceptions.MemberData.cs` — all exception test data
- `{Entity}ServiceTests.Validations.MemberData.cs` — all validation test data

Each provider is a `public static IEnumerable<object[]>` method:

```csharp
// {Entity}ServiceTests.Exceptions.MemberData.cs
public partial class {Entity}ServiceTests
{
    public static IEnumerable<object[]> SqlExceptionAddTestData()
    {
        yield return new object[] { 2627, "UniqueConstraint", "Violation" };
        yield return new object[] { 2601, "DataTruncation", "Truncation" };
        yield return new object[] { 9999, "Generic", "SqlException" };
    }

    public static IEnumerable<object[]> ExceptionAddTestData()
    {
        yield return new object[]
        {
            new DuplicateKeyException("Duplicate"),
            typeof({Entity}DependencyValidationException)
        };
        yield return new object[]
        {
            new DbUpdateException("Update failed"),
            typeof({Entity}DependencyException)
        };
    }
}
```

**Adding coverage = adding yield return lines.** Not writing new test methods.

## Non-Negotiable Rules

| Rule | Why |
|------|-----|
| `VerifyNoOtherCalls()` on EVERY mock in EVERY test | Catches unintended broker calls |
| `DeepClone` expected values | Prevents false passes from shared references |
| Random data via `Tynamix.ObjectFiller` | Prevents assumptions about specific values |
| Given-When-Then with `//` comments | Structure is non-negotiable |
| `[Fact]` for Logic, `[Theory]+[MemberData]` for rest | Efficiency: one method = many scenarios |
| MemberData in dedicated files | Keeps test methods focused |
| No testing Brokers | Zero business logic = nothing to test |
| Test naming: `Should{Action}[When{Condition}]Async` | Consistency across all entities |

## Verification Checklist

Before marking TDD complete for an entity:

- [ ] Every CRUD operation has a Logic test `[Fact]`
- [ ] Every CRUD operation has Validation tests `[Theory]+[MemberData]`
- [ ] Every CRUD operation has Exception tests `[Theory]+[MemberData]`
- [ ] Watched each test fail (RED) before implementing (GREEN)
- [ ] Each test failed for the expected reason (not typo/missing using)
- [ ] `VerifyNoOtherCalls()` on every mock in every test
- [ ] `DeepClone` used for expected values
- [ ] Random data used (ObjectFiller), no hardcoded values
- [ ] MemberData in dedicated provider files
- [ ] All tests pass
- [ ] Build succeeds with zero warnings

Can't check all boxes? You skipped TDD. Start over.

## Common Rationalizations

| Excuse | Reality |
|--------|---------|
| "Too simple to test" | Simple code breaks. MemberData row takes 30 seconds. |
| "I'll write all services then all tests" | One entity at a time. Tests first within each. |
| "The validation is obvious" | Write the MemberData. Just data rows. |
| "I'll add MemberData cases later" | Later never comes. Add every case now. |
| "The exception mapping is boilerplate" | Boilerplate still needs testing. SQL codes vary. |
| "This entity is simple, skip Processing tests" | If it has Processing, it has Processing tests. |
| "Tests after achieve the same goals" | Tests-after = "what does this do?" Tests-first = "what should this do?" |
| "Already manually tested" | Ad-hoc ≠ systematic. No record, can't re-run. |
| "Deleting X hours is wasteful" | Sunk cost. Keeping unverified code is technical debt. |
| "Keep as reference, write tests first" | You'll adapt it. That's tests-after. Delete means delete. |

## Red Flags — STOP and Start Over

- Code before test
- Test after implementation
- Test passes immediately (testing existing behavior — fix test)
- Can't explain why test failed
- Tests added "later"
- Rationalizing "just this once"
- "Keep as reference" or "adapt existing code"
- "TDD is dogmatic, I'm being pragmatic"
- "This is different because..."

**All of these mean: Delete code. Start over with TDD.**

## Debugging Integration

Bug found? Write failing test reproducing it. Follow TDD cycle. Test proves fix and prevents regression. Never fix bugs without a test. Use `standardpowers:systematic-debugging` for root cause investigation.

## Reference

See `references/foundations/tests/` for annotated canonical patterns:
- `UserServiceTests.cs` — mock setup and random data generation
- `UserServiceTests.Logic.Register.cs` — `[Fact]` happy path
- `UserServiceTests.Validations.Register.cs` — `[Theory]+[MemberData]` validation
- `UserServiceTests.Exceptions.Register.cs` — `[Theory]+[MemberData]` exception
- `UserServiceTests.Exceptions.MemberData.cs` — centralised test data provider
- `UserServiceTests.Exceptions.SqlExceptionGenerator.cs` — reflection pattern for SqlException
