---
name: entity-scaffolding
description: Use when adding a new entity to a Standard project — generates complete Broker, Foundation Service, exception classes, and test file skeleton following The Standard's patterns
---

# Entity Scaffolding

## Overview

Generate the complete file skeleton for one entity across all required Standard layers. Every file is named, every partial class stubbed, every test file ready for TDD.

**Core principle:** Same structure every time. The entity name and properties change. The pattern does not.

## When to Use

- Plan says "build Entity X"
- Adding a new domain entity to an existing Standard project
- Need the full file set before starting TDD

**Do NOT use when:** Modifying an existing entity (edit existing files instead).

## What Gets Generated

For a Foundation-level entity named `{Entity}` (replace with actual entity name, e.g., `Student`, `WorkOrder`, `Invoice`):

### 1. Anemic Model

**`Models/{Entity}s/{Entity}.cs`**
```csharp
// {Entity}.cs
namespace {Namespace}.Models.{Entity}s
{
    public class {Entity}
    {
        public Guid Id { get; set; }
        // Properties from spec — anemic, no logic, no constructors, no annotations
        public DateTimeOffset CreatedDate { get; set; }
        public DateTimeOffset? UpdatedDate { get; set; }
    }
}
```

**Rules:**
- No `[Required]`, `[MaxLength]`, or any data annotations — all validation is programmatic
- No methods, no constructors (except default implicit)
- No navigation properties that create coupling
- Properties come from the design spec — every property the UI needs

### 2. Exception Classes

**`Models/{Entity}s/Exceptions/`** — generate ALL of these (11 classes):

```csharp
// Null{Entity}Exception.cs
using Xeptions;
namespace {Namespace}.Models.{Entity}s.Exceptions
{
    public class Null{Entity}Exception : Xeption
    {
        public Null{Entity}Exception()
            : base(message: "{Entity} is null.") { }
    }
}
```

```csharp
// Invalid{Entity}Exception.cs
public class Invalid{Entity}Exception : Xeption
{
    public Invalid{Entity}Exception()
        : base(message: "Invalid {entity}. Please correct the errors and try again.") { }
}
```

```csharp
// NotFound{Entity}Exception.cs
public class NotFound{Entity}Exception : Xeption
{
    public NotFound{Entity}Exception(Guid {entity}Id)
        : base(message: $"Couldn't find {entity} with id: {{{entity}Id}}.") { }
}
```

```csharp
// AlreadyExists{Entity}Exception.cs
public class AlreadyExists{Entity}Exception : Xeption
{
    public AlreadyExists{Entity}Exception(Exception innerException)
        : base(message: "{Entity} already exists.", innerException) { }
}
```

```csharp
// Locked{Entity}Exception.cs
public class Locked{Entity}Exception : Xeption
{
    public Locked{Entity}Exception(Exception innerException)
        : base(message: "{Entity} is locked.", innerException) { }
}
```

```csharp
// FailedStorage{Entity}Exception.cs
public class FailedStorage{Entity}Exception : Xeption
{
    public FailedStorage{Entity}Exception(Exception innerException)
        : base(message: "Failed {entity} storage error occurred, contact support.",
            innerException) { }
}
```

```csharp
// Failed{Entity}ServiceException.cs
public class Failed{Entity}ServiceException : Xeption
{
    public Failed{Entity}ServiceException(Exception innerException)
        : base(message: "Failed {entity} service error occurred, contact support.",
            innerException) { }
}
```

```csharp
// {Entity}ValidationException.cs
public class {Entity}ValidationException : Xeption
{
    public {Entity}ValidationException(Xeption innerException)
        : base(message: "{Entity} validation error occurred, please try again.",
            innerException) { }
}
```

```csharp
// {Entity}DependencyException.cs
public class {Entity}DependencyException : Xeption
{
    public {Entity}DependencyException(Xeption innerException)
        : base(message: "{Entity} dependency error occurred, contact support.",
            innerException) { }
}
```

```csharp
// {Entity}DependencyValidationException.cs
public class {Entity}DependencyValidationException : Xeption
{
    public {Entity}DependencyValidationException(Xeption innerException)
        : base(message: "{Entity} dependency validation error occurred, fix the errors.",
            innerException) { }
}
```

```csharp
// {Entity}ServiceException.cs
public class {Entity}ServiceException : Xeption
{
    public {Entity}ServiceException(Xeption innerException)
        : base(message: "{Entity} service error occurred, contact support.",
            innerException) { }
}
```

### 3. Broker Layer

**`Brokers/Storages/StorageBroker.{Entity}s.cs`**
```csharp
// StorageBroker.{Entity}s.cs
using {Namespace}.Models.{Entity}s;

namespace {Namespace}.Brokers.Storages
{
    public partial class StorageBroker
    {
        public DbSet<{Entity}> {Entity}s { get; set; }

        public async ValueTask<{Entity}> Insert{Entity}Async({Entity} {entity}) =>
            await InsertAsync({entity});

        public async ValueTask<{Entity}> Select{Entity}ByIdAsync(Guid {entity}Id) =>
            await SelectAsync<{Entity}>({entity}Id);

        public IQueryable<{Entity}> SelectAll{Entity}s() =>
            SelectAll<{Entity}>();

        public async ValueTask<{Entity}> Update{Entity}Async({Entity} {entity}) =>
            await UpdateAsync({entity});

        public async ValueTask<{Entity}> Delete{Entity}Async({Entity} {entity}) =>
            await DeleteAsync({entity});
    }
}
```

**`Brokers/Storages/IStorageBroker.{Entity}s.cs`**
```csharp
// IStorageBroker.{Entity}s.cs
using {Namespace}.Models.{Entity}s;

namespace {Namespace}.Brokers.Storages
{
    public partial interface IStorageBroker
    {
        ValueTask<{Entity}> Insert{Entity}Async({Entity} {entity});
        ValueTask<{Entity}> Select{Entity}ByIdAsync(Guid {entity}Id);
        IQueryable<{Entity}> SelectAll{Entity}s();
        ValueTask<{Entity}> Update{Entity}Async({Entity} {entity});
        ValueTask<{Entity}> Delete{Entity}Async({Entity} {entity});
    }
}
```

**Broker rules:** Zero business logic. No if/switch/while. No exception handling. Verbs match technology (Insert/Select/Update/Delete for storage).

### 4. Foundation Service — Interface

**`Services/Foundations/{Entity}s/I{Entity}Service.cs`**
```csharp
// I{Entity}Service.cs
using {Namespace}.Models.{Entity}s;

namespace {Namespace}.Services.Foundations.{Entity}s
{
    public interface I{Entity}Service
    {
        ValueTask<{Entity}> Add{Entity}Async({Entity} {entity});
        ValueTask<{Entity}> Retrieve{Entity}ByIdAsync(Guid {entity}Id);
        IQueryable<{Entity}> RetrieveAll{Entity}s();
        ValueTask<{Entity}> Modify{Entity}Async({Entity} {entity});
        ValueTask<{Entity}> Remove{Entity}ByIdAsync(Guid {entity}Id);
    }
}
```

### 5. Foundation Service — Main File

**`Services/Foundations/{Entity}s/{Entity}Service.cs`** — DI constructor + TryCatch-wrapped stubs:
```csharp
// {Entity}Service.cs
using {Namespace}.Brokers.DateTimes;
using {Namespace}.Brokers.Loggings;
using {Namespace}.Brokers.Storages;
using {Namespace}.Models.{Entity}s;

namespace {Namespace}.Services.Foundations.{Entity}s
{
    public partial class {Entity}Service : I{Entity}Service
    {
        private readonly IStorageBroker storageBroker;
        private readonly IDateTimeBroker dateTimeBroker;
        private readonly ILoggingBroker loggingBroker;

        public {Entity}Service(
            IStorageBroker storageBroker,
            IDateTimeBroker dateTimeBroker,
            ILoggingBroker loggingBroker)
        {
            this.storageBroker = storageBroker;
            this.dateTimeBroker = dateTimeBroker;
            this.loggingBroker = loggingBroker;
        }

        public ValueTask<{Entity}> Add{Entity}Async({Entity} {entity}) =>
        TryCatch(async () =>
        {
            ValidateOnAdd({entity});
            // TDD will fill implementation
            throw new NotImplementedException();
        });

        public ValueTask<{Entity}> Retrieve{Entity}ByIdAsync(Guid {entity}Id) =>
        TryCatch(async () =>
        {
            ValidateOnRetrieve({entity}Id);
            throw new NotImplementedException();
        });

        public IQueryable<{Entity}> RetrieveAll{Entity}s() =>
            this.storageBroker.SelectAll{Entity}s();

        public ValueTask<{Entity}> Modify{Entity}Async({Entity} {entity}) =>
        TryCatch(async () =>
        {
            ValidateOnModify({entity});
            throw new NotImplementedException();
        });

        public ValueTask<{Entity}> Remove{Entity}ByIdAsync(Guid {entity}Id) =>
        TryCatch(async () =>
        {
            ValidateOnRemove({entity}Id);
            throw new NotImplementedException();
        });
    }
}
```

### 6. Foundation Service — Exceptions (FULLY GENERATED)

**`Services/Foundations/{Entity}s/{Entity}Service.Exceptions.cs`**

The TryCatch pattern is mechanical. Generate it completely following the pattern in `references/foundations/services/UserService.Exceptions.cs`. This includes:
- `Returning{Entity}Function` delegate type
- Full try/catch mapping every exception type to the correct categorical exception
- Helper methods: `CreateAndLogValidationException`, `CreateAndLogDependencyException`, `CreateAndLogDependencyValidationException`, `CreateAndLogServiceException`
- SQL error code handling (2627, 2601, 547, 1205, 1222)

Consult `standardpowers:exception-mapping` for the complete mapping rules.

### 7. Foundation Service — Validations Helper (FULLY GENERATED)

**`Services/Foundations/{Entity}s/{Entity}Service.Validations.cs`**
```csharp
// {Entity}Service.Validations.cs
using Xeptions;

namespace {Namespace}.Services.Foundations.{Entity}s
{
    public partial class {Entity}Service
    {
        private static void ProcessValidations(
            Xeption exception,
            params (dynamic Rule, string Parameter)[] validations)
        {
            foreach ((dynamic rule, string parameter) in validations)
            {
                if (rule.Condition)
                {
                    exception.UpsertDataList(
                        key: parameter,
                        value: rule.Message);
                }
            }

            exception.ThrowIfContainsErrors();
        }

        private static dynamic IsInvalid(Guid id) => new
        {
            Condition = id == Guid.Empty,
            Message = "Id is required"
        };

        private static dynamic IsInvalid(string text) => new
        {
            Condition = string.IsNullOrWhiteSpace(text),
            Message = "Text is required"
        };

        private static dynamic IsInvalid(DateTimeOffset date) => new
        {
            Condition = date == default,
            Message = "Date is required"
        };
    }
}
```

### 8. Foundation Service — Validation Stubs (TDD FILLS)

**`Services/Foundations/{Entity}s/{Entity}Service.Validations.Add.cs`**
```csharp
// {Entity}Service.Validations.Add.cs
namespace {Namespace}.Services.Foundations.{Entity}s
{
    public partial class {Entity}Service
    {
        private void ValidateOnAdd({Entity} {entity})
        {
            // TDD will fill: null check (circuit-breaking), then ProcessValidations
            // with structural → logical → external validation rules
        }
    }
}
```

Same stub pattern for:
- **`{Entity}Service.Validations.Modify.cs`** — `ValidateOnModify({Entity} {entity})`
- **`{Entity}Service.Validations.Retrieve.cs`** — `ValidateOnRetrieve(Guid {entity}Id)`
- **`{Entity}Service.Validations.Remove.cs`** — `ValidateOnRemove(Guid {entity}Id)`

### 9. Test Setup (FULLY GENERATED)

**`Tests.Unit/Services/Foundations/{Entity}s/{Entity}ServiceTests.cs`**

Generate following `references/foundations/tests/UserServiceTests.cs`:
- `Mock<IStorageBroker>`, `Mock<IDateTimeBroker>`, `Mock<ILoggingBroker>`
- `I{Entity}Service` instantiated with mocked dependencies
- `CreateRandom{Entity}()` using ObjectFiller with appropriate property configuration
- `GetRandomDateTime()` utility
- Exception comparison utilities (`SameValidationExceptionAs`, `SameExceptionAs`)

### 10. Test Stubs (TDD FILLS)

**Logic tests** — one per CRUD operation:
- `{Entity}ServiceTests.Logic.Add.cs`
- `{Entity}ServiceTests.Logic.Modify.cs`
- `{Entity}ServiceTests.Logic.Remove.cs`
- `{Entity}ServiceTests.Logic.RetrieveAll.cs`
- `{Entity}ServiceTests.Logic.RetrieveById.cs`

Each is an empty partial class:
```csharp
namespace {Namespace}.Tests.Unit.Services.Foundations.{Entity}s
{
    public partial class {Entity}ServiceTests
    {
        // TDD RED phase: write [Fact] test here
    }
}
```

**Validation tests** — one per CRUD:
- `{Entity}ServiceTests.Validations.Add.cs`
- `{Entity}ServiceTests.Validations.Modify.cs`
- `{Entity}ServiceTests.Validations.Remove.cs`
- `{Entity}ServiceTests.Validations.Retrieve.cs`

**Exception tests** — one per CRUD:
- `{Entity}ServiceTests.Exceptions.Add.cs`
- `{Entity}ServiceTests.Exceptions.Modify.cs`
- `{Entity}ServiceTests.Exceptions.Remove.cs`
- `{Entity}ServiceTests.Exceptions.RetrieveAll.cs`
- `{Entity}ServiceTests.Exceptions.RetrieveById.cs`

**MemberData providers** — stubbed:
- `{Entity}ServiceTests.Exceptions.MemberData.cs`
- `{Entity}ServiceTests.Validations.MemberData.cs`

**SqlExceptionGenerator** — FULLY GENERATED (same for every entity):
```csharp
// {Entity}ServiceTests.Exceptions.SqlExceptionGenerator.cs
using System.Runtime.Serialization;
using Microsoft.Data.SqlClient;

namespace {Namespace}.Tests.Unit.Services.Foundations.{Entity}s
{
    public partial class {Entity}ServiceTests
    {
        private static SqlException CreateSqlException(int errorNumber, string errorMessage)
        {
            var error = (SqlError)FormatterServices.GetUninitializedObject(typeof(SqlError));

            // Use reflection to set the error number
            typeof(SqlError)
                .GetField("_number", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                ?.SetValue(error, errorNumber);

            typeof(SqlError)
                .GetField("_message", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                ?.SetValue(error, errorMessage);

            var errors = (SqlErrorCollection)FormatterServices.GetUninitializedObject(typeof(SqlErrorCollection));

            typeof(SqlErrorCollection)
                .GetMethod("Add", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                ?.Invoke(errors, new object[] { error });

            var sqlException = (SqlException)FormatterServices.GetUninitializedObject(typeof(SqlException));

            typeof(SqlException)
                .GetField("_errors", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                ?.SetValue(sqlException, errors);

            typeof(SqlException)
                .GetField("_message", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                ?.SetValue(sqlException, errorMessage);

            return sqlException;
        }
    }
}
```

## Layer Depth Adaptation

If the plan specifies **Processing Service**, ALSO generate:
- `Services/Processings/{Entity}s/I{Entity}ProcessingService.cs`
- `Services/Processings/{Entity}s/{Entity}ProcessingService.cs`
- `Services/Processings/{Entity}s/{Entity}ProcessingService.Exceptions.cs`
- `Services/Processings/{Entity}s/{Entity}ProcessingService.Validations.cs`
- Processing-level exception classes
- Corresponding test files in `Tests.Unit/Services/Processings/{Entity}s/`

If the plan specifies **Orchestration Service**, generate analogous files. Orchestration also gets a `{Entity}OrchestrationService.Mappings.cs` partial for model mapping.

## Generated vs TDD-Filled Summary

| FULLY GENERATED (mechanical) | STUBBED (TDD fills) |
|------------------------------|---------------------|
| Exception classes (all 11) | Public method bodies in main service file |
| TryCatch delegate + exception mapping | Validation methods (Add, Modify, Retrieve, Remove) |
| ProcessValidations helper + IsInvalid helpers | All test methods (Logic, Validation, Exception) |
| Interface (I{Entity}Service) | MemberData providers |
| Constructor / DI wiring | |
| SqlExceptionGenerator | |
| Test setup (mocks, fakers, utilities) | |
| Broker partials + interface partials | |
| Anemic model (properties from spec) | |

## Post-Scaffold Checklist

- [ ] All files created with correct dot-notation naming
- [ ] Namespace matches project structure
- [ ] Entity properties match spec exactly (anemic model, no annotations)
- [ ] All 11 exception classes present
- [ ] TryCatch fully generated (not stubbed) in Exceptions partial
- [ ] ProcessValidations fully generated in Validations partial
- [ ] Test setup fully generated with correct mock types
- [ ] SqlExceptionGenerator fully generated
- [ ] Stubbed files compile (correct class names, usings, partial keyword)
- [ ] Build succeeds with zero errors
- [ ] Ready for TDD: `standardpowers:test-driven-development` is the next step

## Reference

See `references/foundations/services/` for annotated service patterns.
See `references/foundations/tests/` for annotated test patterns.
Consult `standardpowers:exception-mapping` for the exception hierarchy.
Consult `standardpowers:layer-navigation` for layer placement decisions.
