// ══════════════════════════════════════════════════════════════════════════════
// STANDARDPOWERS REFERENCE: Foundation Service Tests — Exceptions: Modify
//
// PATTERNS DEMONSTRATED:
// • Dual exception tests: SqlException (error codes) + general exceptions (EF types)
// • Modify exceptions need TWO mock setups: SelectByIdAsync (returns user) + UpdateAsync (throws)
// • SQL test: SqlModelException wraps SqlException, DependencyException wraps that
// • General test adds DbUpdateConcurrencyException -> LockedModelException mapping
// • LogCritical for SQL exceptions vs LogError for general exceptions — severity distinction
// • SelectByIdAsync verified as Times.Once — proves the lookup happened before the failure
// • UpdateUserAsync verified as Times.Once — proves the update was attempted
// • Switch expression with 3 cases: DuplicateKey, Concurrency, DbUpdate + default
//
// CARRY FORWARD: Two-mock setup for modify exceptions, severity-based logging,
//                concurrency exception mapping to LockedModelException,
//                verify both broker calls even when second one throws
// DO NOT CARRY: Entity names (User), specific error codes, broker method names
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
        [MemberData(nameof(SqlExceptionModifyTestData))]
        public async Task ShouldThrowUserSqlExceptionOnModifyIfSqlExceptionOccursAsync(int errorCode, string expectedKey, string expectedValue)
        {
            // given
            User someUser = CreateRandomUser();
            SqlException sqlException = CreateSqlException(errorCode, "Test error message");

            var expectedUserSqlException = new SqlModelException<User>(sqlException);
            expectedUserSqlException.UpsertDataList(key: expectedKey, value: expectedValue);
            var expectedUserServiceException = new DependencyException<User>(expectedUserSqlException);

            // Arrange mock to return a valid user for SelectUserByIdAsync
            this.userManagementBrokerMock.Setup(broker =>
                broker.SelectUserByIdAsync(It.IsAny<Guid>()))
                    .ReturnsAsync(someUser);

            // Arrange mock to throw SqlException for UpdateUserAsync
            this.userManagementBrokerMock.Setup(broker =>
                broker.UpdateUserAsync(It.IsAny<User>()))
                    .ThrowsAsync(sqlException);

            // when
            ValueTask<User> modifyUserTask = this.userService.ModifyUserAsync(someUser);

            // then
            DependencyException<User> actualUserServiceException =
                await Assert.ThrowsAsync<DependencyException<User>>(() => modifyUserTask.AsTask());

            Assert.Equal(expectedUserServiceException.Message, actualUserServiceException.Message);

            this.dateTimeBrokerMock.Verify(broker =>
                broker.GetCurrentDateTime(),
                    Times.Once);

            this.loggingBrokerMock.Verify(
                broker => broker.LogCritical(It.Is<Exception>(exception =>
                    SameValidationExceptionAs(exception, expectedUserServiceException))),
                        Times.Once);

            // Verify SelectUserByIdAsync is called exactly once
            this.userManagementBrokerMock.Verify(broker =>
                broker.SelectUserByIdAsync(It.IsAny<Guid>()),
                    Times.Once);

            // Verify UpdateUserAsync is called exactly once
            this.userManagementBrokerMock.Verify(broker =>
                broker.UpdateUserAsync(It.IsAny<User>()),
                    Times.Once);

            this.userManagementBrokerMock.VerifyNoOtherCalls();
            this.dateTimeBrokerMock.VerifyNoOtherCalls();
            this.loggingBrokerMock.VerifyNoOtherCalls();
        }

        [Theory]
        [MemberData(nameof(ExceptionModifyTestData))]
        public async Task ShouldThrowExpectedExceptionOnModifyWhenSpecificExceptionOccurs(
            Exception thrownException, Type expectedExceptionType)
        {
            // given
            User someUser = CreateRandomUser();

            Exception expectedUserServiceException = thrownException switch
            {
                DuplicateKeyException => new DependencyException<User>(
                    new DuplicateKeyModelException<User>(
                        new DuplicateKeyException("A duplicate key error occurred. Please ensure " +
                                                  "the data you're entering is unique and try again."))),

                DbUpdateConcurrencyException => new DependencyException<User>(
                    new LockedModelException<User>(
                        new DbUpdateConcurrencyException("A concurrency conflict has occurred when " +
                        "                                 updating user data."))),
                DbUpdateException => new DependencyException<User>(
                    new FailedStorageModelException<User>(
                        new DbUpdateException("An error occurred while updating the database. " +
                                              "Please try again, and if the problem persists, contact support."))),

                _ => new ServiceException<User>(new Exception("Generic error message")),
            };

            // Arrange mock to return a valid user for SelectUserByIdAsync
            this.userManagementBrokerMock.Setup(broker =>
                broker.SelectUserByIdAsync(It.IsAny<Guid>()))
                    .ReturnsAsync(someUser);

            // Arrange mock to throw SqlException for UpdateUserAsync
            this.userManagementBrokerMock.Setup(broker =>
                broker.UpdateUserAsync(It.IsAny<User>()))
                    .ThrowsAsync(thrownException);

            // when
            ValueTask<User> modifyUserTask = this.userService.ModifyUserAsync(someUser);

            // then
            Exception actualUserServiceException = await Assert.ThrowsAsync(expectedExceptionType, () => modifyUserTask.AsTask());

            Assert.Equal(expectedUserServiceException.Message, actualUserServiceException.Message);

            this.loggingBrokerMock.Verify(
                broker => broker.LogError(It.Is<Exception>(exception =>
                    SameValidationExceptionAs(exception, expectedUserServiceException))),
                        Times.Once);

            this.dateTimeBrokerMock.Verify(broker =>
                broker.GetCurrentDateTime(),
                    Times.Once);

            this.loggingBrokerMock.Verify(
                broker => broker.LogError(It.Is<Exception>(exception =>
                    SameValidationExceptionAs(exception, expectedUserServiceException))),
                        Times.Once);

            // Verify SelectUserByIdAsync is called exactly once
            this.userManagementBrokerMock.Verify(broker =>
                broker.SelectUserByIdAsync(It.IsAny<Guid>()),
                    Times.Once);

            // Verify UpdateUserAsync is called exactly once
            this.userManagementBrokerMock.Verify(broker =>
                broker.UpdateUserAsync(It.IsAny<User>()),
                    Times.Once);

            this.userManagementBrokerMock.VerifyNoOtherCalls();
            this.dateTimeBrokerMock.VerifyNoOtherCalls();
            this.loggingBrokerMock.VerifyNoOtherCalls();
        }
    }
}
