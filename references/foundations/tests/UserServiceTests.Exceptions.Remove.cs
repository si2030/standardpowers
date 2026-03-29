// ══════════════════════════════════════════════════════════════════════════════
// STANDARDPOWERS REFERENCE: Foundation Service Tests — Exceptions: Remove
//
// PATTERNS DEMONSTRATED:
// • Dual exception tests for Remove: SqlException + general exceptions
// • Remove exceptions need TWO mock setups: SelectByIdAsync (returns user) + DeleteAsync (throws)
// • SQL test: specific user ID set on the created random user — proves ID flows through
// • Verify DeleteUserAsync with predicate: It.Is<User>(user => user.Id == someUserId)
// • GetCurrentDateTime verified as Times.Never — delete has no timestamp logic
// • General test: no DuplicateKeyException case — delete cannot cause duplicates
// • Switch expression: Concurrency -> LockedModel, DbUpdate -> FailedStorage, default
//
// CARRY FORWARD: Remove-specific exception mapping (no duplicate key case),
//                ID-based predicate verification on delete broker call,
//                Times.Never for timestamp broker
// DO NOT CARRY: Entity names (User), specific error codes, broker method names
//
// NOTE: Source filename was lowercase "userServiceTests" — corrected to "UserServiceTests" here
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
        [MemberData(nameof(SqlExceptionDeleteTestData))]
        public async Task ShouldThrowUserSqlExceptionOnDeleteIfSqlExceptionOccursAsync(int errorCode, string expectedKey, string expectedValue)
        {
            // given
            Guid someUserId = Guid.NewGuid();
            User someUser = CreateRandomUser(); // Create a User object
            someUser.Id = someUserId; // Set the User's ID
            SqlException sqlException = CreateSqlException(errorCode, "Test error message");

            var expectedUserSqlException = new SqlModelException<User>(sqlException);
            expectedUserSqlException.UpsertDataList(key: expectedKey, value: expectedValue);
            var expectedUserServiceException = new DependencyException<User>(expectedUserSqlException);

            // Arrange mocks
            this.userManagementBrokerMock.Setup(broker =>
                broker.SelectUserByIdAsync(someUserId))
                    .ReturnsAsync(someUser); // Return the User object when SelectUserByIdAsync is called

            this.userManagementBrokerMock.Setup(broker =>
                broker.DeleteUserAsync(someUser)) // Expect a User object here
                    .ThrowsAsync(sqlException);

            // when
            ValueTask<User> deleteUserTask = this.userService.RemoveUserByIdAsync(someUserId);

            // then
            DependencyException<User> actualUserServiceException =
                await Assert.ThrowsAsync<DependencyException<User>>(() => deleteUserTask.AsTask());

            Assert.Equal(expectedUserServiceException.Message, actualUserServiceException.Message);

            this.dateTimeBrokerMock.Verify(broker =>
                broker.GetCurrentDateTime(),
                    Times.Never);

            this.loggingBrokerMock.Verify(
                broker => broker.LogCritical(It.Is<Exception>(exception =>
                    SameValidationExceptionAs(exception, expectedUserServiceException))),
                        Times.Once);

            // Verify SelectUserByIdAsync is called exactly once with the expected UserId
            this.userManagementBrokerMock.Verify(broker =>
                broker.SelectUserByIdAsync(someUserId),
                    Times.Once);

            // Verify DeleteUserAsync is called exactly once with a User object
            this.userManagementBrokerMock.Verify(broker =>
                broker.DeleteUserAsync(It.Is<User>(user => user.Id == someUserId)),
                    Times.Once);

            this.userManagementBrokerMock.VerifyNoOtherCalls();
            this.dateTimeBrokerMock.VerifyNoOtherCalls();
            this.loggingBrokerMock.VerifyNoOtherCalls();
        }

        [Theory]
        [MemberData(nameof(ExceptionDeleteTestData))]
        public async Task ShouldThrowExpectedExceptionOnDeleteWhenSpecificExceptionOccurs(
            Exception thrownException, Type expectedExceptionType)
        {
            // given
            Guid someUserId = Guid.NewGuid(); // Use a GUID to represent the user ID

            Exception expectedUserServiceException = thrownException switch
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

            // Arrange mock to return a valid user for SelectUserByIdAsync
            this.userManagementBrokerMock.Setup(broker =>
                broker.SelectUserByIdAsync(someUserId))
                    .ReturnsAsync(CreateRandomUser());

            // Arrange mock to throw exception for DeleteUserAsync
            this.userManagementBrokerMock.Setup(broker =>
                broker.DeleteUserAsync(It.IsAny<User>()))
                    .ThrowsAsync(thrownException);

            // when
            ValueTask<User> deleteUserTask = this.userService.RemoveUserByIdAsync(someUserId);

            // then
            Exception actualUserServiceException =
                await Assert.ThrowsAsync(expectedExceptionType, () => deleteUserTask.AsTask());

            Assert.Equal(expectedUserServiceException.Message, actualUserServiceException.Message);

            this.loggingBrokerMock.Verify(
                broker => broker.LogError(It.Is<Exception>(exception =>
                    SameValidationExceptionAs(exception, expectedUserServiceException))),
                        Times.Once);

            this.dateTimeBrokerMock.Verify(broker =>
                broker.GetCurrentDateTime(),
                    Times.Never);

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
                broker.DeleteUserAsync(It.IsAny<User>()),
                    Times.Once);

            this.userManagementBrokerMock.VerifyNoOtherCalls();
            this.dateTimeBrokerMock.VerifyNoOtherCalls();
            this.loggingBrokerMock.VerifyNoOtherCalls();
        }
    }
}
