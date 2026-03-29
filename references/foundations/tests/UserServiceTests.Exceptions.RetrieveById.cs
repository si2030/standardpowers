// ══════════════════════════════════════════════════════════════════════════════
// STANDARDPOWERS REFERENCE: Foundation Service Tests — Exceptions: RetrieveById
//
// PATTERNS DEMONSTRATED:
// • Dual exception tests for RetrieveById: SqlException + general exceptions
// • Single mock setup — only SelectByIdAsync throws (no pre-step needed for retrieve)
// • SQL test: DependencyException wraps SqlModelException wraps SqlException
// • General test: no DuplicateKeyException — reads cannot cause duplicates
// • GetCurrentDateTime verified as Times.Never — retrieve has no timestamp logic
// • SelectByIdAsync verified as Times.Once — proves the query was attempted
// • Switch expression: Concurrency -> LockedModel, DbUpdate -> FailedStorage, default
//
// CARRY FORWARD: Simple single-mock exception test for reads, Times.Never for unused brokers,
//                no duplicate key case for read operations
// DO NOT CARRY: Entity names (User), specific error codes, broker method names
//
// Source: JobsLedger.Web.Api.Tests.Unit — production Standard test suite
// ══════════════════════════════════════════════════════════════════════════════

using System;
using System.Threading.Tasks;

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
        [MemberData(nameof(SqlExceptionRetrieveByIdTestData))]
        public async Task ShouldThrowUserSqlExceptionOnRetrieveByIdIfSqlExceptionOccursAsync(
            int errorCode, string expectedKey, string expectedValue)
        {
            // given
            Guid userId = Guid.NewGuid();
            SqlException sqlException = CreateSqlException(errorCode, "Test error message");

            var expectedUserSqlException = new SqlModelException<User>(sqlException);
            expectedUserSqlException.UpsertDataList(key: expectedKey, value: expectedValue);
            var expectedUserServiceException = new DependencyException<User>(expectedUserSqlException);

            // Arrange mock to throw SqlException for SelectUserByIdAsync
            this.userManagementBrokerMock.Setup(broker =>
                broker.SelectUserByIdAsync(It.IsAny<Guid>()))
                    .ThrowsAsync(sqlException);

            // when
            ValueTask<User> retrieveUserTask = this.userService.RetrieveUserByIdAsync(userId);

            // then
            DependencyException<User> actualUserServiceException =
                await Assert.ThrowsAsync<DependencyException<User>>(() => retrieveUserTask.AsTask());

            Assert.Equal(expectedUserServiceException.Message, actualUserServiceException.Message);

            this.loggingBrokerMock.Verify(
              broker => broker.LogCritical(It.Is<Exception>(exception =>
                  SameValidationExceptionAs(exception, expectedUserServiceException))),
                      Times.Once);

            this.dateTimeBrokerMock.Verify(broker =>
                broker.GetCurrentDateTime(),
                    Times.Never);

            this.userManagementBrokerMock.Verify(broker =>
                broker.SelectUserByIdAsync(It.IsAny<Guid>()),
                    Times.Once);

            this.userManagementBrokerMock.VerifyNoOtherCalls();
            this.dateTimeBrokerMock.VerifyNoOtherCalls();
            this.loggingBrokerMock.VerifyNoOtherCalls();

        }

        [Theory]
        [MemberData(nameof(ExceptionRetrieveByIdTestData))]
        public async Task ShouldThrowExpectedExceptionOnRetrieveByIdWhenSpecificExceptionOccurs(
            Exception thrownException, Type expectedExceptionType)
        {
            // given
            Guid userId = Guid.NewGuid();

            Exception expectedUserDependencyException = thrownException switch
            {
                DbUpdateConcurrencyException => new DependencyException<User>(
                    new LockedModelException<User>(
                        new DbUpdateConcurrencyException("A concurrency conflict has occurred when " +
                        "                                 updating user data."))),

                DbUpdateException => new DependencyException<User>(
                    new FailedStorageModelException<User>(
                        new DbUpdateException("An error occurred while updating the database. " +
                                              "Please try again, and if the problem persists, contact support."))),

                _ => new DependencyException<User>(new Exception("Generic error message")),
            };

            // Arrange mock to throw specific exception for SelectUserByIdAsync
            this.userManagementBrokerMock.Setup(broker =>
                broker.SelectUserByIdAsync(userId))
                    .ThrowsAsync(thrownException);

            // when
            ValueTask<User> retrieveUserTask = this.userService.RetrieveUserByIdAsync(userId);

            // then
            Exception actualUserServiceException = await Assert.ThrowsAsync(expectedExceptionType, () => retrieveUserTask.AsTask());

            Assert.Equal(expectedUserDependencyException.Message, actualUserServiceException.Message);

            this.loggingBrokerMock.Verify(
                broker => broker.LogError(It.Is<Exception>(exception =>
                    SameValidationExceptionAs(exception, expectedUserDependencyException))),
                        Times.Once);

            this.dateTimeBrokerMock.Verify(broker =>
                broker.GetCurrentDateTime(),
                    Times.Never);

            this.userManagementBrokerMock.Verify(broker =>
                broker.SelectUserByIdAsync(userId),
                    Times.Once);

            this.userManagementBrokerMock.VerifyNoOtherCalls();
            this.dateTimeBrokerMock.VerifyNoOtherCalls();
            this.loggingBrokerMock.VerifyNoOtherCalls();
        }
    }
}
