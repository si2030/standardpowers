// ══════════════════════════════════════════════════════════════════════════════
// STANDARDPOWERS REFERENCE: Foundation Service Tests — Validations: Retrieve
//
// PATTERNS DEMONSTRATED:
// • TWO retrieve validation paths: RetrieveById (storage-null) and RetrieveAll (pagination)
// • [Fact] for RetrieveById null-storage check — StorageValidationModelException with AddData
// • [Theory]+[MemberData(nameof(InvalidRetrieveParameters))] for pagination validation
// • PaginationValidationModelException<T> — separate exception for pagination-specific errors
// • AddErrors (plural) for pagination — accumulates validation tuples into exception
// • Assert.IsType<> — verifies InnerException type for pagination validation
// • Pagination validation checks: negative skip, invalid phone number format
// • ValidationUtilities.IsValidPhoneNumber — shared utility, tested indirectly via service
//
// CARRY FORWARD: Storage-null validation for retrieve, pagination validation with MemberData,
//                PaginationValidationModelException, AddErrors pattern
// DO NOT CARRY: Entity names (User), filter parameters, specific validation rules
//
// Source: JobsLedger.Web.Api.Tests.Unit — production Standard test suite
// ══════════════════════════════════════════════════════════════════════════════

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using JobsLedger.Web.Api.Models.Exceptions;
using JobsLedger.Web.Api.Models.Users;
using JobsLedger.Web.Api.Services.Utilities;

using Moq;

using Xunit;

namespace JobsLedger.Web.Api.Tests.Unit.Services.Foundations.Users
{

    public partial class UserServiceTests
    {
        // Basic Validations.
        [Fact]
        public async Task ShouldThrowStorageValidationExceptionOnRetrieveWhenStorageUserIsNullAndLogItAsync()
        {
            // given
            DateTimeOffset currentDateTime = this.dateTimeBrokerMock.Object.GetCurrentDateTime();
            Guid userId = Guid.NewGuid();
            User nullStorageUser = null;

            var storageUserValidationException = new StorageValidationModelException<User>();
            storageUserValidationException.AddData(
                key: nameof(User.Id),
                values: $"Couldn't find user with id: {userId}.");

            var expectedUserServiceException = new ServiceException<User>(storageUserValidationException);

            this.userManagementBrokerMock.Setup(broker =>
                broker.SelectUserByIdAsync(userId))
                    .ReturnsAsync(nullStorageUser);

            this.dateTimeBrokerMock.Setup(broker =>
                broker.GetCurrentDateTime())
                    .Returns(currentDateTime);

            // when
            ValueTask<User> retrieveUserTask = this.userService.RetrieveUserByIdAsync(userId);

            // then
            ServiceException<User> actualUserServiceException =
                await Assert.ThrowsAsync<ServiceException<User>>(() => retrieveUserTask.AsTask());

            Assert.Equal(expectedUserServiceException.Message, actualUserServiceException.Message);

            this.dateTimeBrokerMock.Verify(broker =>
                broker.GetCurrentDateTime(),
                    Times.Once);

            this.userManagementBrokerMock.Verify(broker =>
                broker.SelectUserByIdAsync(userId),
                    Times.Once);

            this.loggingBrokerMock.Verify(broker => broker.LogError(
                It.Is<Exception>(exception =>
                    SameExceptionAs(exception, expectedUserServiceException))),
                        Times.Once);

            this.loggingBrokerMock.VerifyNoOtherCalls();
            this.userManagementBrokerMock.VerifyNoOtherCalls();
            this.dateTimeBrokerMock.VerifyNoOtherCalls();
        }

        // RetrieveAllUsersAsync - pagination

        #region RetrieveAllUsersAsync

        [Theory]
        [MemberData(nameof(InvalidRetrieveParameters))]
        public async Task ShouldThrowExceptionsOnRetrieveAllWhenParametersAreInvalidAndLogItAsync(
            int invalidSkip,
            int validTake,
            string validFirstName,
            string validFamilyName,
            string invalidPhoneNumber,
            string validEmail)
        {
            // given
            var validationErrors = new List<(string Key, string Message)>();

            if (invalidSkip < 0)
            {
                validationErrors.Add((Key: "skip", Message: "Skip parameter cannot be negative."));
            }

            if (!ValidationUtilities.IsValidPhoneNumber(invalidPhoneNumber))
            {
                validationErrors.Add((Key: "phoneNumber", Message: "Provided phone number is not in a valid format."));
            }

            var paginationValidationException = new PaginationValidationModelException<User>();
            foreach (var (Key, Message) in validationErrors)
            {
                paginationValidationException.AddErrors(Key, new List<string> { Message });
            }

            var expectedUserServiceException = new ServiceException<User>(paginationValidationException);

            // when
            async Task action() => await this.userService.RetrieveAllUsersAsync(
                invalidSkip,
                validTake,
                validFirstName,
                validFamilyName,
                invalidPhoneNumber,
                validEmail);

            // then
            var userServiceException = await Assert.ThrowsAsync<ServiceException<User>>(action);
            Assert.IsType<PaginationValidationModelException<User>>(userServiceException.InnerException);

            this.dateTimeBrokerMock.Verify(broker =>
            broker.GetCurrentDateTime(),
            Times.Never);

            this.loggingBrokerMock.Verify(broker =>
               broker.LogError(It.Is<Exception>(exception =>
                   SameExceptionAs(exception, expectedUserServiceException))),
                       Times.Once);

            this.loggingBrokerMock.Verify(
                broker => broker.LogError(It.Is<Exception>(exception =>
                    SameValidationExceptionAs(exception, expectedUserServiceException))),
                        Times.Once);

            this.userManagementBrokerMock.Verify(broker =>
                broker.UpdateUserAsync(It.IsAny<User>()),
                    Times.Never);

            this.dateTimeBrokerMock.VerifyNoOtherCalls();
            this.loggingBrokerMock.VerifyNoOtherCalls();
            this.userManagementBrokerMock.VerifyNoOtherCalls();

        }
        #endregion
    }
}
