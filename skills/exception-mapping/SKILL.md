---
name: exception-mapping
description: Use when implementing or debugging exception handling in Standard services — provides complete exception hierarchy, TryCatch pattern, SQL error code mapping, and diagnostic guide
---

# Exception Mapping

**Type:** Reference skill. Consult when implementing exception handling in any Standard service layer or when diagnosing exception-related failures.

## Overview

The Standard uses a layered exception system. Each service layer catches exceptions from the layer below and wraps them in its own categorized exception type. This creates a predictable, diagnosable chain from broker failures up through to HTTP responses.

There are exactly four exception categories: **Validation**, **DependencyValidation**, **Dependency**, and **Service**. Every exception in the system falls into one of these four categories. No custom exception types outside this taxonomy.

## Exception Categories Per Layer

Foundation Services produce four exception categories. Every higher layer follows the same pattern, wrapping the layer below.

### Foundation Exceptions

| Category | When It Fires | Inner Exception Examples |
|----------|---------------|--------------------------|
| **Validation** | Input fails structural or logical validation. Caller's fault. | `InvalidUserException` (null, empty, bad format), `NotFoundUserException` (storage returned null) |
| **DependencyValidation** | Input was valid, but the dependency (broker) rejected it for a data-integrity reason. Caller's fault, detected by dependency. | `AlreadyExistsUserException` (duplicate key from SQL 2627), `LockedUserException` (SQL 1222 timeout) |
| **Dependency** | The dependency (broker) failed for reasons unrelated to the input. Not caller's fault. | `SqlException` (connection timeout), `DbUpdateException` (constraint violation on a column the caller did not provide) |
| **Service** | Anything unexpected. Catch-all safety net. | `Exception` (null reference, index out of range, any unhandled type) |

**Naming convention:** `{Category}{Entity}Exception`
- `Validation{Entity}Exception`
- `DependencyValidation{Entity}Exception`
- `Dependency{Entity}Exception`
- `Service{Entity}Exception`

Each exception class wraps an inner exception that carries the specific detail.

## Processing Wraps Foundation

Processing catches Foundation exceptions and wraps them one level up:

| Foundation Throws | Processing Wraps As |
|-------------------|---------------------|
| `ValidationUserException` | `DependencyValidationUserProcessingException` — "my dependency says the input is bad" |
| `DependencyValidationUserException` | `DependencyValidationUserProcessingException` — same category, re-wrapped |
| `DependencyUserException` | `DependencyUserProcessingException` — "my dependency's dependency failed" |
| `ServiceUserException` | `DependencyUserProcessingException` — "my dependency had an internal failure" |
| Any unexpected `Exception` | `ServiceUserProcessingException` — catch-all |

**Key insight:** Foundation's `Validation` becomes Processing's `DependencyValidation`. Foundation's `Dependency` and `Service` both become Processing's `Dependency`. This is because from Processing's perspective, Foundation is its dependency.

## Orchestration Wraps Processing

Same pattern, one more layer of wrapping:

| Processing Throws | Orchestration Wraps As |
|-------------------|------------------------|
| `DependencyValidationUserProcessingException` | `DependencyValidationOrderOrchestrationException` |
| `DependencyUserProcessingException` | `DependencyOrderOrchestrationException` |
| `ServiceUserProcessingException` | `DependencyOrderOrchestrationException` |
| Any unexpected `Exception` | `ServiceOrderOrchestrationException` |

Note: Orchestration uses its own entity name (e.g., `Order`), not the entity of the service it wraps. The inner exception chain preserves the full trail.

## Exposer Maps to HTTP

The Exposer (API Controller) catches the outermost service exception and maps it to an HTTP status code. No wrapping — just mapping.

| Exception Category | HTTP Status | Meaning |
|--------------------|-------------|---------|
| `Validation*Exception` | **400 Bad Request** | Caller sent invalid data |
| `NotFound*Exception` (inner of Validation) | **404 Not Found** | Entity does not exist |
| `AlreadyExists*Exception` (inner of DependencyValidation) | **409 Conflict** | Duplicate / already exists |
| `Locked*Exception` (inner of DependencyValidation) | **423 Locked** | Resource locked or deadlocked |
| `Dependency*Exception` | **500 Internal Server Error** | Infrastructure failure |
| `Service*Exception` | **500 Internal Server Error** | Unexpected internal failure |

For `404` and `409`, the Exposer inspects the `InnerException` type to distinguish between sub-cases of Validation and DependencyValidation.

## The TryCatch Pattern

Every Foundation Service has a `TryCatch` method defined in its `Service.Exceptions.cs` partial file. This is the single exception-handling boundary for the entire service.

```csharp
// {Entity}Service.Exceptions.cs

using System;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace YourApp.Services.Foundations.{Entity}s
{
    public partial class {Entity}Service
    {
        private delegate ValueTask<{Entity}> Returning{Entity}Function();
        private delegate ValueTask<IQueryable<{Entity}>> ReturningQueryable{Entity}Function();

        private async ValueTask<{Entity}> TryCatch(
            Returning{Entity}Function returning{Entity}Function)
        {
            try
            {
                return await returning{Entity}Function();
            }
            catch (Invalid{Entity}Exception invalid{Entity}Exception)
            {
                throw CreateValidation{Entity}Exception(invalid{Entity}Exception);
            }
            catch (NotFound{Entity}Exception notFound{Entity}Exception)
            {
                throw CreateValidation{Entity}Exception(notFound{Entity}Exception);
            }
            catch (DbUpdateConcurrencyException dbUpdateConcurrencyException)
            {
                var locked{Entity}Exception =
                    new Locked{Entity}Exception(dbUpdateConcurrencyException);

                throw CreateDependencyValidation{Entity}Exception(locked{Entity}Exception);
            }
            catch (DbUpdateException dbUpdateException)
            {
                var sqlException = dbUpdateException.GetBaseException() as SqlException;

                if (sqlException != null)
                {
                    switch (sqlException.Number)
                    {
                        case 2627: // Unique constraint violation
                        case 2601: // Unique index violation
                            var alreadyExists{Entity}Exception =
                                new AlreadyExists{Entity}Exception(sqlException);

                            throw CreateDependencyValidation{Entity}Exception(
                                alreadyExists{Entity}Exception);

                        case 547:  // FK constraint violation
                            var fkViolation{Entity}Exception =
                                new Invalid{Entity}ReferenceException(sqlException);

                            throw CreateDependencyValidation{Entity}Exception(
                                fkViolation{Entity}Exception);

                        case 1205: // Deadlock
                        case 1222: // Lock timeout
                            var lockedSql{Entity}Exception =
                                new Locked{Entity}Exception(sqlException);

                            throw CreateDependencyValidation{Entity}Exception(
                                lockedSql{Entity}Exception);
                    }
                }

                var dependency{Entity}Exception =
                    new FailedStorage{Entity}Exception(dbUpdateException);

                throw CreateDependency{Entity}Exception(dependency{Entity}Exception);
            }
            catch (SqlException sqlException)
            {
                var dependency{Entity}Exception =
                    new FailedStorage{Entity}Exception(sqlException);

                throw CreateDependency{Entity}Exception(dependency{Entity}Exception);
            }
            catch (Exception exception)
            {
                var service{Entity}Exception =
                    new FailedService{Entity}Exception(exception);

                throw CreateService{Entity}Exception(service{Entity}Exception);
            }
        }

        private Validation{Entity}Exception CreateValidation{Entity}Exception(
            Exception innerException)
        {
            return new Validation{Entity}Exception(
                message: "Validation error occurred, fix the errors and try again.",
                innerException: innerException);
        }

        private DependencyValidation{Entity}Exception CreateDependencyValidation{Entity}Exception(
            Exception innerException)
        {
            return new DependencyValidation{Entity}Exception(
                message: "Dependency validation error occurred, contact support.",
                innerException: innerException);
        }

        private Dependency{Entity}Exception CreateDependency{Entity}Exception(
            Exception innerException)
        {
            return new Dependency{Entity}Exception(
                message: "Dependency error occurred, contact support.",
                innerException: innerException);
        }

        private Service{Entity}Exception CreateService{Entity}Exception(
            Exception innerException)
        {
            return new Service{Entity}Exception(
                message: "Service error occurred, contact support.",
                innerException: innerException);
        }
    }
}
```

**Key points:**
- The delegate type (`Returning{Entity}Function`) matches the return type of your public methods. Add additional delegate types for other return shapes (e.g., `IQueryable`, `Task<PaginatedList<T>>`).
- Catch order matters: most specific first (`Invalid`, `NotFound`), then `DbUpdateConcurrencyException`, then `DbUpdateException` (with SQL number switch), then raw `SqlException`, then catch-all `Exception`.
- The four `Create*Exception` helper methods keep the catch blocks clean.

## SQL Error Code Mapping

When a `DbUpdateException` wraps a `SqlException`, the SQL error number determines the exception category:

| SQL Error Code | Meaning | Maps To |
|----------------|---------|---------|
| **2627** | Unique constraint violation (duplicate primary key or unique constraint) | `AlreadyExists{Entity}Exception` → **DependencyValidation** |
| **2601** | Unique index violation (duplicate value in unique index) | `AlreadyExists{Entity}Exception` → **DependencyValidation** |
| **547** | Foreign key constraint violation (referencing non-existent parent or deleting referenced parent) | `InvalidReference{Entity}Exception` → **DependencyValidation** |
| **1205** | Deadlock victim (SQL Server chose this transaction as the deadlock victim) | `Locked{Entity}Exception` → **DependencyValidation** |
| **1222** | Lock request timeout (waited too long for a lock) | `Locked{Entity}Exception` → **DependencyValidation** |

Any `DbUpdateException` with an unrecognized SQL error code falls through to **Dependency** (infrastructure failure).

## ProcessValidations Pattern

Foundation validations use a dynamic rule-building pattern with `Validate()` and `ThrowIfContainsErrors()`. This is defined in `{Entity}Service.Validations.cs`.

```csharp
// {Entity}Service.Validations.cs

using System;
using System.Collections.Generic;

namespace YourApp.Services.Foundations.{Entity}s
{
    public partial class {Entity}Service
    {
        private static void Validate(params (dynamic Rule, string Parameter)[] validations)
        {
            var invalid{Entity}Exception = new Invalid{Entity}Exception(
                message: "{Entity} is invalid.");

            foreach ((dynamic rule, string parameter) in validations)
            {
                if (rule.Condition)
                {
                    invalid{Entity}Exception.UpsertDataList(
                        key: parameter,
                        value: rule.Message);
                }
            }

            invalid{Entity}Exception.ThrowIfContainsErrors();
        }

        private static dynamic IsInvalid(Guid id) => new
        {
            Condition = id == Guid.Empty,
            Message = "Id is invalid."
        };

        private static dynamic IsInvalid(string text) => new
        {
            Condition = string.IsNullOrWhiteSpace(text),
            Message = "Text is required."
        };

        private static dynamic IsInvalid(DateTimeOffset date) => new
        {
            Condition = date == default,
            Message = "Date is required."
        };

        private static dynamic IsNotSame(
            DateTimeOffset firstDate,
            DateTimeOffset secondDate,
            string secondParameterName) => new
        {
            Condition = firstDate != secondDate,
            Message = $"Date is not the same as {secondParameterName}."
        };

        private static dynamic IsNotRecent(DateTimeOffset date, DateTimeOffset now) => new
        {
            Condition = (now - date).TotalSeconds is > 60 or < 0,
            Message = "Date is not recent."
        };

        private static dynamic IsSame(
            Guid firstId,
            Guid secondId,
            string secondParameterName) => new
        {
            Condition = firstId == secondId,
            Message = $"Id is the same as {secondParameterName}."
        };

        // ── Validation orchestrators ─────────────────────────────────────

        private void ValidateFieldsOnRegister({Entity} {entity})
        {
            Validate(
                (Rule: IsInvalid({entity}.Id), Parameter: nameof({Entity}.Id)),
                (Rule: IsInvalid({entity}.Name), Parameter: nameof({Entity}.Name)),
                (Rule: IsInvalid({entity}.Email), Parameter: nameof({Entity}.Email))
            );
        }

        private void ValidateFieldsOnModify({Entity} {entity})
        {
            Validate(
                (Rule: IsInvalid({entity}.Id), Parameter: nameof({Entity}.Id)),
                (Rule: IsInvalid({entity}.Name), Parameter: nameof({Entity}.Name)),
                (Rule: IsInvalid({entity}.Email), Parameter: nameof({Entity}.Email)),
                (Rule: IsInvalid({entity}.UpdatedDate), Parameter: nameof({Entity}.UpdatedDate))
            );
        }

        private void ValidateAuditFieldsOnRegister({Entity} {entity})
        {
            Validate(
                (Rule: IsInvalid({entity}.CreatedDate), Parameter: nameof({Entity}.CreatedDate)),
                (Rule: IsInvalid({entity}.CreatedBy), Parameter: nameof({Entity}.CreatedBy)),
                (Rule: IsNotRecent({entity}.CreatedDate, this.dateTimeBroker.GetCurrentDateTime()),
                    Parameter: nameof({Entity}.CreatedDate))
            );
        }

        private void ValidateAuditFieldsOnModify({Entity} {entity})
        {
            Validate(
                (Rule: IsInvalid({entity}.UpdatedDate), Parameter: nameof({Entity}.UpdatedDate)),
                (Rule: IsInvalid({entity}.UpdatedBy), Parameter: nameof({Entity}.UpdatedBy)),
                (Rule: IsNotRecent({entity}.UpdatedDate, this.dateTimeBroker.GetCurrentDateTime()),
                    Parameter: nameof({Entity}.UpdatedDate)),
                (Rule: IsNotSame(
                    firstDate: {entity}.UpdatedDate,
                    secondDate: {entity}.CreatedDate,
                    secondParameterName: nameof({Entity}.CreatedDate)),
                    Parameter: nameof({Entity}.UpdatedDate))
            );
        }

        private static void Validate{Entity}IdIsNotEmpty(Guid {entity}Id)
        {
            Validate(
                (Rule: IsInvalid({entity}Id), Parameter: nameof({Entity}.Id))
            );
        }

        private static void ValidateStorageIsNotNull({Entity} maybe{Entity}, Guid {entity}Id)
        {
            if (maybe{Entity} is null)
            {
                throw new NotFound{Entity}Exception(
                    message: $"{Entity} with id {{{entity}Id}} not found.");
            }
        }
    }
}
```

**Key points:**
- `Validate()` collects ALL validation failures before throwing. It does not short-circuit on the first error. Callers get every invalid field in one response.
- `UpsertDataList` adds key-value pairs to the exception's `Data` dictionary. Multiple violations on the same field append.
- `ThrowIfContainsErrors()` only throws if at least one rule's `Condition` was `true`. If all validations pass, execution continues normally.
- `IsInvalid`, `IsNotSame`, `IsNotRecent`, `IsSame` are reusable rule helpers. Add more as needed for your entity's domain rules.
- Storage-null checks use a direct `throw` (not `Validate()`) because a missing entity is a single-point failure, not a field validation.

## Validation Ordering

Validations within a method must be ordered from cheapest to most expensive:

```
1. STRUCTURAL (cheapest — pure in-memory checks)
   ├─ Null / empty / default Guid checks
   ├─ String length, format, range
   └─ Required field presence

2. LOGICAL (moderate — in-memory but business-rule dependent)
   ├─ Date range validity (start before end)
   ├─ Status transition validity
   ├─ Cross-field consistency (UpdatedDate > CreatedDate)
   └─ Audit field checks

3. EXTERNAL (most expensive — requires a broker call)
   ├─ Check existence in storage
   ├─ Validate foreign key references
   └─ Compare against storage state (optimistic concurrency)
```

**Circuit-breaking for null:** If the entity itself is null, there is no point checking its fields. Check for null first, throw immediately, skip everything else:

```csharp
private void ValidateOnRegister({Entity} {entity})
{
    // Circuit-break: if null, nothing else to check
    if ({entity} is null)
    {
        throw new Null{Entity}Exception(message: "{Entity} is null.");
    }

    // Now safe to access fields
    ValidateFieldsOnRegister({entity});
    ValidateAuditFieldsOnRegister({entity});
}
```

## Diagnostic Guide

When an exception reaches the Exposer, the inner exception chain tells you exactly what happened and where. Read from outside in.

### Exception Type to Diagnosis

| Exception Type | What It Means | Where to Look |
|----------------|---------------|---------------|
| `Validation{Entity}Exception` | Caller sent bad data | Check the `Data` dictionary for field names and messages. Fix the request payload. |
| `NotFound{Entity}Exception` (inner) | Entity does not exist in storage | Check the ID being passed. Verify the record exists in the database. |
| `AlreadyExists{Entity}Exception` (inner) | Duplicate key violation | Check which unique constraint was violated (primary key? unique index?). |
| `Locked{Entity}Exception` (inner) | Deadlock or lock timeout | Check for concurrent operations on the same row. Review transaction isolation levels. |
| `InvalidReference{Entity}Exception` (inner) | FK constraint violated | The referenced parent record does not exist, or a child record prevents deletion. |
| `DependencyValidation{Entity}Exception` | Data-integrity rejection from storage | Inspect inner exception for SQL error code. Usually a constraint violation. |
| `Dependency{Entity}Exception` | Infrastructure failure | Check SQL connectivity, connection strings, network. The storage broker failed. |
| `FailedStorage{Entity}Exception` (inner) | Raw storage failure detail | The actual `SqlException` or `DbUpdateException` is inside. Read its message. |
| `Service{Entity}Exception` | Unexpected/unhandled failure | Check the inner exception. This is the catch-all — could be a `NullReferenceException`, `ArgumentException`, or any other unhandled type. This usually indicates a bug in the service code. |

### Layer Tracing Example

When debugging, unwrap the exception chain layer by layer:

```
HTTP 409 Conflict
  └─ DependencyValidationUserOrchestrationException
       └─ DependencyValidationUserProcessingException
            └─ DependencyValidationUserException
                 └─ AlreadyExistsUserException
                      └─ SqlException (Number: 2627)
                           "Violation of UNIQUE KEY constraint 'IX_Users_Email'.
                            Cannot insert duplicate key in object 'dbo.Users'."
```

Reading this chain from outside in:
1. **HTTP 409** — the Exposer mapped it to Conflict
2. **Orchestration DependencyValidation** — my dependency reported a validation issue
3. **Processing DependencyValidation** — same, passed through from below
4. **Foundation DependencyValidation** — the storage broker rejected the data
5. **AlreadyExistsUser** — specifically, a duplicate key
6. **SQL 2627** — unique constraint on the `Email` column

Every layer preserves the chain. No information is lost. The outermost type tells the Exposer what HTTP status to return. The innermost exception tells the developer exactly what went wrong.

## Reference

For a complete production example of Foundation Service exception handling, see:

`references/foundations/services/UserService.Exceptions.cs`

This reference file demonstrates the full TryCatch pattern, delegate types, catch ordering, SQL error mapping, and helper methods for a real entity.
