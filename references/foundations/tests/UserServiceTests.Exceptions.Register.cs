// ══════════════════════════════════════════════════════════════════════════════
// STANDARDPOWERS REFERENCE: Foundation Service Tests — Exceptions: Register
//
// PATTERNS DEMONSTRATED:
// • TWO exception test methods per CRUD operation: SqlException + general exceptions
// • [Theory]+[MemberData(nameof(SqlExceptionRegisterTestData))] — SQL error code mapping
// • SqlModelException<T> wraps raw SqlException with error-code-specific messages
// • DependencyException<T> — outer wrapper indicating infrastructure/dependency failure
// • UpsertDataList — adds error metadata (key/value) to exception for diagnostics
// • LogCritical for SQL exceptions — infrastructure failures are critical-severity
// • [Theory]+[MemberData(nameof(ExceptionRegisterTestData))] — EF/general exception mapping
// • Switch expression maps exception types to wrapper types:
//   DuplicateKeyException -> DuplicateKeyModelException -> DependencyException
//   DbUpdateException -> FailedStorageModelException -> DependencyException
// • Assert.ThrowsAsync with expected Type parameter — polymorphic exception assertion
// • Broker ThrowsAsync setup — simulates infrastructure failure in the storage layer
//
// CARRY FORWARD: Dual exception tests (SQL + general), DependencyException wrapping,
//                LogCritical for SQL, switch expression for exception mapping,
//                error code parameterisation via MemberData
// DO NOT CARRY: Entity names (User), specific error codes, specific exception messages
//
// Source: JobsLedger.Web.Api.Tests.Unit — production Standard test suite
// ══════════════════════════════════════════════════════════════════════════════

using System;
using System.Threading.Tasks;

using EFxceptions.Models.Exceptions;

using JobsLedger.Web.Api.Models.Exceptions;
using JobsLedger.Web.Api.Models.Users;

using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

using Moq;

using Xunit;

namespace JobsLedger.Web.Api.Tests.Unit.Services.Foundations.Users
{
    public partial class UserServiceTests
    {
        [Theory]
        [MemberData(nameof(SqlExceptionRegisterTestData))]
        public async Task ShouldThrowUserSqlExceptionOnRegisterIfSqlExceptionOccursAsync(int errorCode, string expectedKey, string expectedValue)
        {
            // given
            User newUser = CreateRandomUser();
            newUser.Id = Guid.Empty;
            newUser.CreatedDate = default;

            string password = GetRandomPassword();
            SqlException sqlException = CreateSqlException(errorCode, "Test error message");

            var expectedUserSqlException = new SqlModelException<User>(sqlException);
            expectedUserSqlException.UpsertDataList(key: expectedKey, value: expectedValue);
            var expectedUserServiceException = new DependencyException<User>(expectedUserSqlException);

            // Arrange mock to throw SqlException for InsertUserAsync
            this.userManagementBrokerMock.Setup(broker =>
                broker.InsertUserAsync(It.IsAny<User>(), It.IsAny<string>()))
                    .ThrowsAsync(sqlException);

            // when
            ValueTask<User> registerUserTask = this.userService.RegisterUserAsync(newUser, password);

            // then
            DependencyException<User> actualUserServiceException =
                await Assert.ThrowsAsync<DependencyException<User>>(() => registerUserTask.AsTask());

            Assert.Equal(expectedUserServiceException.Message, actualUserServiceException.Message);

            this.dateTimeBrokerMock.Verify(broker =>
                broker.GetCurrentDateTime(),
                    Times.Once);

            this.loggingBrokerMock.Verify(
                broker => broker.LogCritical(It.Is<Exception>(exception =>
                    SameValidationExceptionAs(exception, expectedUserServiceException))),
                        Times.Once);

            // Verify InsertUserAsync is called exactly once
            this.userManagementBrokerMock.Verify(broker =>
                broker.InsertUserAsync(It.IsAny<User>(), It.IsAny<string>()),
                    Times.Once);

            this.userManagementBrokerMock.VerifyNoOtherCalls();
            this.dateTimeBrokerMock.VerifyNoOtherCalls();
            this.loggingBrokerMock.VerifyNoOtherCalls();
        }

        [Theory]
        [MemberData(nameof(ExceptionRegisterTestData))]
        public async Task ShouldThrowExpectedExceptionOnRegisterWhenSpecificExceptionOccurs(
            Exception thrownException, Type expectedExceptionType)
        {
            // given
            User newUser = CreateRandomUser();
            newUser.Id = Guid.Empty; // Simulating a new user with no ID
            newUser.CreatedDate = default; // Setting default CreatedDate

            string password = GetRandomPassword();

            Exception expectedUserServiceException = thrownException switch
            {
                DuplicateKeyException => new DependencyException<User>(
                    new DuplicateKeyModelException<User>(
                        new DuplicateKeyException("A duplicate key error occurred. Please ensure " +
                                                  "the data you're entering is unique and try again."))),

                DbUpdateException => new DependencyException<User>(
                    new FailedStorageModelException<User>(
                        new DbUpdateException("An error occurred while updating the database. " +
                                              "Please try again, and if the problem persists, contact support."))),

                _ => new DependencyException<User>(new Exception("Generic error message")),
            };

            // Arrange mock to throw SqlException for InsertUserAsync
            this.userManagementBrokerMock.Setup(broker =>
                broker.InsertUserAsync(It.IsAny<User>(), It.IsAny<string>()))
                    .ThrowsAsync(thrownException);

            // when
            ValueTask<User> registerUserTask = this.userService.RegisterUserAsync(newUser, password);

            // then
            Exception actualUserServiceException = await Assert.ThrowsAsync(expectedExceptionType, () => registerUserTask.AsTask());

            Assert.Equal(expectedUserServiceException.Message, actualUserServiceException.Message);

            this.loggingBrokerMock.Verify(
                broker => broker.LogError(It.Is<Exception>(exception =>
                    SameValidationExceptionAs(exception, expectedUserServiceException))),
                        Times.Once);

            this.dateTimeBrokerMock.Verify(broker =>
                broker.GetCurrentDateTime(),
                    Times.Once);

            this.userManagementBrokerMock.Verify(broker =>
                broker.InsertUserAsync(It.IsAny<User>(), It.IsAny<string>()),
                    Times.Once);

            this.userManagementBrokerMock.VerifyNoOtherCalls();
            this.dateTimeBrokerMock.VerifyNoOtherCalls();
            this.loggingBrokerMock.VerifyNoOtherCalls();
        }
    }
}
