// ══════════════════════════════════════════════════════════════════════════════
// STANDARDPOWERS REFERENCE: Foundation Service Tests — Exceptions MemberData
//
// PATTERNS DEMONSTRATED:
// • Centralised IEnumerable<object[]> providers for ALL exception test data
// • TWO provider types per CRUD operation:
//   1. SqlException__TestData — (errorCode, expectedKey, expectedValue) tuples
//   2. Exception__TestData — (thrownException, expectedExceptionType) tuples
// • SQL error code coverage per operation:
//   - Register/Retrieve: 2627 (unique constraint), 2601 (truncation), 9999 (generic)
//   - Modify/Remove: adds 1205 (lock), 1222 (deadlock), 547 (FK constraint)
// • General exception types per operation:
//   - Register: DuplicateKeyException, DbUpdateException
//   - Modify: DuplicateKeyException, DbUpdateConcurrencyException, DbUpdateException
//   - Remove: DbUpdateConcurrencyException, DbUpdateException (no duplicate key)
//   - Retrieve: DbUpdateConcurrencyException, DbUpdateException (no duplicate key)
// • Operation-specific error codes — write ops have more codes than read ops
// • typeof(DependencyException<T>) as expected type — maps to the wrapper exception
//
// CARRY FORWARD: Centralised exception MemberData, dual providers per operation,
//                operation-appropriate error code selection, exception-to-type mapping
// DO NOT CARRY: Entity names (User), specific error codes, specific exception messages
//
// Source: JobsLedger.Web.Api.Tests.Unit — production Standard test suite
// ══════════════════════════════════════════════════════════════════════════════

using System.Collections.Generic;

using EFxceptions.Models.Exceptions;

using JobsLedger.Web.Api.Models.Exceptions;
using JobsLedger.Web.Api.Models.Users;

using Microsoft.EntityFrameworkCore;

namespace JobsLedger.Web.Api.Tests.Unit.Services.Foundations.Users
{
    public partial class UserServiceTests
    {
        // Register Section
        public static IEnumerable<object[]> SqlExceptionRegisterTestData()
        {
            yield return new object[] { 2627, "UniqueConstraintViolationException",
        "Unique constraint violation occurred. Duplicate data detected. (Error code: 2627)." };

            yield return new object[] { 2601, "DataTruncationException",
        "Data provided was truncated during user operation (Error code: 2601)." };

            // Generic SQL error not explicitly covered in the switch cases
            yield return new object[] { 9999, "SqlException",
        "An error occurred while accessing user data (Error code: 9999)." };
        }

        public static IEnumerable<object[]> ExceptionRegisterTestData()
        {
            yield return new object[] {
                new DuplicateKeyException("A duplicate key error occurred. Please ensure the data you're entering is unique and try again."),
                typeof(DependencyException<User>)
            };

            yield return new object[] {
                new DbUpdateException("An error occurred while updating the database. Please try again, and if the problem persists, contact support."),
                typeof(DependencyException<User>)
            };
        }

        // Retrieve Section
        public static IEnumerable<object[]> SqlExceptionRetrieveByIdTestData()
        {
            yield return new object[] { 2627, "UniqueConstraintViolationException",
                "Unique constraint violation occurred. Duplicate data detected. (Error code: 2627)." };

            yield return new object[] { 2601, "DataTruncationException",
                "Data provided was truncated during user operation (Error code: 2601)." };

            // Generic SQL error not explicitly covered in the switch cases
            yield return new object[] { 9999, "SqlException",
                "An error occurred while accessing user data (Error code: 9999)." };
        }

        public static IEnumerable<object[]> ExceptionRetrieveByIdTestData()
        {
            yield return new object[] {
                new DbUpdateConcurrencyException("A concurrency conflict has occurred."),
                typeof(DependencyException<User>)
            };

            yield return new object[] {
                new DbUpdateException("An error occurred while updating the database."),
                typeof(DependencyException<User>)
            };
        }

        public static IEnumerable<object[]> SqlExceptionRetrieveAllUsersTestData()
        {
            yield return new object[] { 2627, "UniqueConstraintViolationException",
                "Unique constraint violation occurred. Duplicate data detected. (Error code: 2627)." };

            yield return new object[] { 2601, "DataTruncationException",
                "Data provided was truncated during user operation (Error code: 2601)." };

            // Generic SQL error not explicitly covered in the switch cases
            yield return new object[] { 9999, "SqlException",
                "An error occurred while accessing user data (Error code: 9999)." };
        }

        public static IEnumerable<object[]> ExceptionRetrieveAllUsersTestData()
        {
            yield return new object[] {
                new DbUpdateConcurrencyException("A concurrency conflict has occurred."),
                typeof(DependencyException<User>)
            };

            yield return new object[] {
                new DbUpdateException("An error occurred while updating the database."),
                typeof(DependencyException<User>)
            };
        }

        // Modify Section
        public static IEnumerable<object[]> SqlExceptionModifyTestData()
        {
            yield return new object[] { 1205, "ForeignKeyConstraintViolationException",
                "User data locked by another process (Error code: 1205). Please try again later." };

            yield return new object[] { 1222, "DeadlockException",
                "Deadlock occurred during user operation (Error code: 1222). Please retry." };

            yield return new object[] { 547, "ForeignKeyConstraintViolationException",
                "Foreign key constraint violation occurred (Error code: 547)." };

            yield return new object[] { 2627, "UniqueConstraintViolationException",
                "Unique constraint violation occurred. Duplicate data detected. (Error code: 2627)." };

            yield return new object[] { 2601, "DataTruncationException",
                "Data provided was truncated during user operation (Error code: 2601)." };

            // Generic SQL error not explicitly covered in the switch cases
            yield return new object[] { 9999, "SqlException",
                "An error occurred while accessing user data (Error code: 9999)." };
        }

        public static IEnumerable<object[]> ExceptionModifyTestData()
        {
            yield return new object[] {
                new DuplicateKeyException("A duplicate key error occurred. Please ensure the data you're entering is unique and try again."),
                typeof(DependencyException<User>)
            };

            yield return new object[] {
                new DbUpdateConcurrencyException("A concurrency conflict has occurred when updating user data."),
                typeof(DependencyException<User>)
            };

            yield return new object[] {
                new DbUpdateException("An error occurred while updating the database. Please try again, and if the problem persists, contact support."),
                typeof(DependencyException<User>)
            };
        }

        // Remove Section

        public static IEnumerable<object[]> SqlExceptionDeleteTestData()
        {
            yield return new object[] { 1205, "ForeignKeyConstraintViolationException",
                "User data locked by another process (Error code: 1205). Please try again later." };

            yield return new object[] { 1222, "DeadlockException",
                "Deadlock occurred during user operation (Error code: 1222). Please retry." };

            yield return new object[] { 547, "ForeignKeyConstraintViolationException",
                "Foreign key constraint violation occurred (Error code: 547)." };

            // Generic SQL error not explicitly covered in the switch cases
            yield return new object[] { 9999, "SqlException",
                "An error occurred while accessing user data (Error code: 9999)." };
        }

        public static IEnumerable<object[]> ExceptionDeleteTestData()
        {
            yield return new object[] {
                new DbUpdateConcurrencyException("A concurrency conflict has occurred when updating user data."),
                typeof(DependencyException<User>)
            };

            yield return new object[] {
                new DbUpdateException("An error occurred while updating the database. Please try again, and if the problem persists, contact support."),
                typeof(DependencyException<User>)
            };
        }
    }
}
