// ══════════════════════════════════════════════════════════════════════════════
// STANDARDPOWERS REFERENCE: Foundation Service Tests — Validations: Remove
//
// PATTERNS DEMONSTRATED:
// • TWO validation checks for Remove: invalid ID (Guid.Empty) and storage-not-found (null)
// • Both are [Fact] tests — Remove validation is simple, no parameterised combos needed
// • NotFoundModelException<T> — specific exception for "entity not found" scenarios
// • First test: Guid.Empty check — circuit-breaks before any broker call (Times.Never)
// • Second test: SelectByIdAsync returns null — proves storage lookup failure path
// • SameExceptionAs (not SameValidationExceptionAs) — simpler comparison for non-validation
// • Delete broker (DeleteUserAsync) verified as Times.Never — must not delete what doesn't exist
//
// CARRY FORWARD: Two-check remove validation (invalid ID + not found), NotFoundModelException,
//                [Fact] for each check, circuit-breaking on empty GUID
// DO NOT CARRY: Entity names (User), broker method names
//
// Source: JobsLedger.Web.Api.Tests.Unit — production Standard test suite
// ══════════════════════════════════════════════════════════════════════════════

using System;
using System.Threading.Tasks;

using JobsLedger.Web.Api.Models.Exceptions;
using JobsLedger.Web.Api.Models.Users;

using Moq;

using Xunit;

namespace JobsLedger.Web.Api.Tests.Unit.Services.Foundations.Users
{
    public partial class UserServiceTests
    {
        [Fact]
        public async Task ShouldThrowValidatonExceptionOnDeleteWhenUserIdIsInvalidAndLogItAsync()
        {
            // given
            Guid randomUserId = Guid.Empty;
            Guid inputUserId = randomUserId;

            var notFoundUserException = new NotFoundModelException<User>(inputUserId);

            var expectedUserServiceException = new ServiceException<User>(notFoundUserException);

            // when
            ValueTask<User> deleteUserTask = this.userService.RemoveUserByIdAsync(inputUserId);

            // then
            ServiceException<User> actualUserServiceException =
                await Assert.ThrowsAsync<ServiceException<User>>(() => deleteUserTask.AsTask());

            Assert.Equal(expectedUserServiceException.Message, actualUserServiceException.Message);

            this.dateTimeBrokerMock.Verify(broker =>
                broker.GetCurrentDateTime(),
                    Times.Never);

            this.loggingBrokerMock.Verify(broker =>
                broker.LogError(It.Is<Exception>(exception =>
                    SameExceptionAs(exception, expectedUserServiceException))),
                        Times.Once);

            this.userManagementBrokerMock.Verify(broker =>
                broker.DeleteUserAsync(It.IsAny<User>()),
                    Times.Never);

            this.userManagementBrokerMock.VerifyNoOtherCalls();
            this.loggingBrokerMock.VerifyNoOtherCalls();
            this.dateTimeBrokerMock.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task ShouldThrowValidatonExceptionOnDeleteWhenStorageUserIsInvalidAndLogItAsync()
        {
            // given
            Guid randomUserId = Guid.NewGuid();
            Guid inputUserId = randomUserId;
            User invalidStorageUser = null;
            var notFoundUserException = new NotFoundModelException<User>(inputUserId);

            var expectedUserValidationException =
                new ServiceException<User>(notFoundUserException);

            this.userManagementBrokerMock.Setup(broker =>
                broker.SelectUserByIdAsync(inputUserId))
                    .ReturnsAsync(invalidStorageUser);

            // when
            ValueTask<User> deleteUserTask =
                this.userService.RemoveUserByIdAsync(inputUserId);

            // then
            ServiceException<User> actualUserServiceException =
               await Assert.ThrowsAsync<ServiceException<User>>(() => deleteUserTask.AsTask());

            Assert.Equal(expectedUserValidationException.Message, actualUserServiceException.Message);

            this.loggingBrokerMock.Verify(broker => broker.LogError(
                It.Is<Exception>(exception =>
                    SameExceptionAs(exception, expectedUserValidationException))),
                        Times.Once);

            this.dateTimeBrokerMock.Verify(broker =>
                broker.GetCurrentDateTime(),
                    Times.Never);

            this.userManagementBrokerMock.Verify(broker =>
                broker.SelectUserByIdAsync(inputUserId),
                    Times.Once);

            this.dateTimeBrokerMock.VerifyNoOtherCalls();
            this.loggingBrokerMock.VerifyNoOtherCalls();
            this.userManagementBrokerMock.VerifyNoOtherCalls();
        }
    }
}
