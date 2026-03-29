# Foundation Service Tests — Reference Suite

Production test suite from JobsLedger.Web.Api, annotated for StandardPowers code generation.

## File Index

| File | Purpose | Test Count |
|------|---------|-----------|
| `UserServiceTests.cs` | **Hub** — partial class setup, mocks, ObjectFiller, exception comparators | 0 (setup only) |
| `UserServiceTests.Logic.Register.cs` | Happy path: Register | 1 [Fact] |
| `UserServiceTests.Logic.Modify.cs` | Happy path: Modify | 1 [Fact] |
| `UserServiceTests.Logic.Remove.cs` | Happy path: Remove | 1 [Fact] |
| `UserServiceTests.Logic.RetrieveAll.cs` | Happy path: RetrieveAll (paginated) | 1 [Fact] |
| `UserServiceTests.Logic.RetrieveById.cs` | Happy path: RetrieveById | 1 [Fact] |
| `UserServiceTests.Validations.Register.cs` | Null guard + field-level + audit validation for Register | 1 [Fact] + 2 [Theory] |
| `UserServiceTests.Validations.Modify.cs` | Null guard + field + audit + storage-null + storage-consistency for Modify | 2 [Fact] + 3 [Theory] |
| `UserServiceTests.Validations.Remove.cs` | Empty GUID guard + storage-not-found for Remove | 2 [Fact] |
| `UserServiceTests.Validations.Retrieve.cs` | Storage-null for RetrieveById + pagination validation for RetrieveAll | 1 [Fact] + 1 [Theory] |
| `UserServiceTests.Validations.MemberData.cs` | All validation test data providers (6 methods) | 0 (data only) |
| `UserServiceTests.Exceptions.Register.cs` | SqlException + general exception handling for Register | 2 [Theory] |
| `UserServiceTests.Exceptions.Modify.cs` | SqlException + general exception handling for Modify | 2 [Theory] |
| `UserServiceTests.Exceptions.Remove.cs` | SqlException + general exception handling for Remove | 2 [Theory] |
| `UserServiceTests.Exceptions.RetrieveById.cs` | SqlException + general exception handling for RetrieveById | 2 [Theory] |
| `UserServiceTests.Exceptions.RetrieveAllUsers.cs` | SqlException + general exception handling for RetrieveAll | 2 [Theory] |
| `UserServiceTests.Exceptions.MemberData.cs` | All exception test data providers (12 methods) | 0 (data only) |
| `UserServiceTests.Exceptions.SqlExceptionGenerator.cs` | Reflection-based SqlException factory | 0 (utility only) |

## Test Organisation by Concern

Tests are separated into three concern areas, each in its own set of partial class files:

### Logic (Happy Path)
One `[Fact]` per CRUD operation. Tests the golden path: valid input in, correct output out, correct broker calls made, nothing else called. These are the simplest tests and are written first.

### Validations (Guard Rails)
Tests that the service rejects bad input correctly. Organised in tiers:
1. **Basic** — null input check (circuit-breaker, `[Fact]`)
2. **Field-Level** — invalid field values (`[Theory]` + `[MemberData]`)
3. **Audit-Level** — invalid audit timestamps (`[Theory]` + `[MemberData]`)
4. **Storage-Null** — entity not found in database (`[Fact]`)
5. **Storage-Consistency** — input vs storage mismatch (`[Theory]` + `[MemberData]`)

Not every operation has all five tiers. Register has tiers 1-3. Modify has all five. Remove has tiers 1 and 4. Retrieve has tiers 4 and pagination validation.

### Exceptions (Infrastructure Failures)
Tests that infrastructure exceptions (SQL errors, EF exceptions) are caught, wrapped in the correct exception hierarchy, logged at the correct severity, and re-thrown. Two test methods per operation:
1. **SqlException** — parameterised by error code, wrapped in `SqlModelException<T>` then `DependencyException<T>`, logged as `LogCritical`
2. **General exceptions** — EF types (`DuplicateKeyException`, `DbUpdateException`, `DbUpdateConcurrencyException`), wrapped per type, logged as `LogError`

## Why [Fact] for Logic and [Theory]+[MemberData] for Everything Else

**Logic tests** have exactly one happy path per operation. There is only one correct way for valid data to flow through the service. One `[Fact]` is sufficient.

**Validation tests** need to cover many invalid input combinations (null, empty, whitespace, invalid format, wrong state). `[Theory]` with `[MemberData]` generates one test run per invalid combination from a centralised data provider. This avoids writing dozens of nearly-identical test methods.

**Exception tests** need to cover multiple SQL error codes and exception types. Same rationale — `[MemberData]` parameterises the error codes and exception types so one test method covers all scenarios.

## Why VerifyNoOtherCalls is Non-Negotiable

Every single test method ends with `VerifyNoOtherCalls()` on ALL mocks — even mocks that should not have been called at all. This is the most important assertion in the entire test suite because it proves:

1. **No hidden side effects** — the service did not make unexpected broker calls
2. **Circuit-breaking works** — if validation fails, no broker calls happen (Times.Never + VerifyNoOtherCalls)
3. **Complete isolation** — each test proves exactly what the service did and did NOT do
4. **Regression detection** — if someone adds a new broker call to the service, existing tests will fail because VerifyNoOtherCalls will detect the unexpected call

Without this, a test could pass while the service makes unwanted database calls, logs extra errors, or triggers side effects that nobody intended.

## Why DeepClone

Used in storage-consistency validation tests (Modify). The test creates an input entity and needs a separate storage entity with different audit dates (CreatedDate, UpdatedDate) to simulate the "what's in the database doesn't match what was submitted" scenario.

`DeepClone()` (from Force.DeepCloner) creates an independent copy. Without it, both variables would reference the same object, and changing dates on one would change both — making the mismatch test impossible.

## Why Random Data

`CreateRandomUser()` uses ObjectFiller (Tynamix) to generate entities with random but realistic values (real names, valid addresses, random emails, random phone numbers). This matters because:

1. **No implicit dependencies** — tests don't accidentally pass because of a specific hardcoded value
2. **Edge case discovery** — random values occasionally hit boundary conditions that fixed values would miss
3. **Test independence** — no two test runs use the same data, preventing order-dependent failures
4. **Intent clarity** — when you see `CreateRandomUser()`, you know the specific values don't matter; when you see a hardcoded value, you know it DOES matter

## TDD Build Order

When building a new Foundation Service and its tests, follow this order:

### Phase 1: Logic Tests (write first)
1. Write `ServiceTests.cs` (hub with mocks and setup)
2. Write `ServiceTests.Logic.Register.cs` — one [Fact]
3. Implement the Register method in the service to make it pass
4. Repeat for Modify, Remove, RetrieveById, RetrieveAll

At this point, the happy path works end-to-end.

### Phase 2: Validation Tests
5. Write `ServiceTests.Validations.MemberData.cs` — all data providers
6. Write `ServiceTests.Validations.Register.cs` — null guard + field + audit
7. Implement validation logic in the service
8. Repeat for Modify (most complex — 5 tiers), Remove, Retrieve

At this point, the service rejects all invalid input correctly.

### Phase 3: Exception Tests
9. Write `ServiceTests.Exceptions.SqlExceptionGenerator.cs`
10. Write `ServiceTests.Exceptions.MemberData.cs` — all error code/exception providers
11. Write `ServiceTests.Exceptions.Register.cs`
12. Implement try-catch exception handling in the service
13. Repeat for Modify, Remove, RetrieveById, RetrieveAll

At this point, the service handles all infrastructure failures gracefully.

### Why This Order
- Logic first because you need the happy path working before you can test rejection paths
- Validations second because they are service-internal logic (no infrastructure)
- Exceptions last because they depend on the service structure being complete

## Exception Type Hierarchy

```
ServiceException<T>                    — validation failures (service-layer)
  ├── NullModelException<T>            — null input
  ├── ValidationModelException<T>      — field-level validation
  ├── AuditValidationModelException<T> — audit date validation
  ├── StorageValidationModelException<T> — storage consistency
  ├── NotFoundModelException<T>        — entity not found
  └── PaginationValidationModelException<T> — pagination params

DependencyException<T>                 — infrastructure failures (dependency-layer)
  ├── SqlModelException<T>             — raw SQL errors (by error code)
  ├── DuplicateKeyModelException<T>    — unique constraint via EF
  ├── LockedModelException<T>          — concurrency conflict
  └── FailedStorageModelException<T>   — general DB failure
```
