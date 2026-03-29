// ══════════════════════════════════════════════════════════════════════════════
// STANDARDPOWERS REFERENCE: Foundation Service Tests — SqlException Generator
//
// PATTERNS DEMONSTRATED:
// • Reflection-based SqlException creation — SqlException has no public constructors
// • Three-step construction:
//   1. Create SqlError via non-public 8-parameter constructor (BindingFlags.NonPublic)
//   2. Create SqlErrorCollection via Activator.CreateInstance (nonPublic: true)
//   3. Add SqlError to collection via non-public "Add" method
//   4. Create SqlException via non-public 4-parameter constructor
// • Error code parameterisation — allows testing different SQL error code paths
// • Shared utility — used by ALL exception test files via the partial class
// • SqlModelException<T> created for verification (test-only, proves wrapper works)
//
// CARRY FORWARD: Reflection pattern for creating sealed/internal exceptions,
//                parameterised error codes, shared via partial class
// DO NOT CARRY: Specific constructor parameter counts (may vary by .NET version)
//
// Source: JobsLedger.Web.Api.Tests.Unit — production Standard test suite
// ══════════════════════════════════════════════════════════════════════════════

using System;
using System.Linq;
using System.Reflection;

using JobsLedger.Web.Api.Models.Exceptions;
using JobsLedger.Web.Api.Models.Users;

using Microsoft.Data.SqlClient;

namespace JobsLedger.Web.Api.Tests.Unit.Services.Foundations.Users
{
    public partial class UserServiceTests
    {
        public static SqlException CreateSqlException(int errorNumber, string errorMessage)
        {
            // Create an instance of SqlError
            var ctor = typeof(SqlError).GetConstructors(BindingFlags.NonPublic | BindingFlags.Instance)
                                       .First(c => c.GetParameters().Length == 8); // Adjust the length based on .NET version
            var sqlError = (SqlError)ctor.Invoke(new object[] { errorNumber, (byte)0, (byte)0, "Server", errorMessage, "Procedure", 0, new Exception() });

            // Create an instance of SqlErrorCollection and add the SqlError to it
            var errorCollection = (SqlErrorCollection)Activator.CreateInstance(typeof(SqlErrorCollection), nonPublic: true);
            typeof(SqlErrorCollection).GetMethod("Add", BindingFlags.NonPublic | BindingFlags.Instance)
                                      .Invoke(errorCollection, new object[] { sqlError });

            // Create an instance of SqlException using the SqlErrorCollection
            var sqlExceptionCtor = typeof(SqlException).GetConstructors(BindingFlags.NonPublic | BindingFlags.Instance)
                                                       .First(c => c.GetParameters().Length == 4);
            var sqlException = (SqlException)sqlExceptionCtor.Invoke(new object[] { errorMessage, errorCollection, null, Guid.NewGuid() });

            // For testing purposes only.
            var userSqlException = new SqlModelException<User>(sqlException);

            return sqlException;
        }
    }
}
