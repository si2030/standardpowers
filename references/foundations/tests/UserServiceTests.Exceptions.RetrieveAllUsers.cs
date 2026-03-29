// ══════════════════════════════════════════════════════════════════════════════
// STANDARDPOWERS REFERENCE: Foundation Service Tests — Exceptions: RetrieveAllUsers
//
// PATTERNS DEMONSTRATED:
// • Dual exception tests for RetrieveAll: SqlException + general exceptions
// • Paginated query (SelectAllUsersAsync) with full parameter pass-through
// • Task<PaginatedList<T>> return type — different from ValueTask<T> used by other ops
// • Assert.ThrowsAsync with async lambda — wraps Task (not ValueTask.AsTask())
// • SQL test: full parameter set passed to broker setup and verification
// • General test: Concurrency + DbUpdate cases — same mapping as other operations
// • No DuplicateKeyException case — list operations cannot cause duplicates
//
// CARRY FORWARD: Paginated exception test pattern, full parameter verification,
//                Task vs ValueTask distinction, no duplicate key for list ops
// DO NOT CARRY: Entity names (User), filter parameters, pagination specifics
//
// Source: JobsLedger.Web.Api.Tests.Unit — production Standard test suite
// ══════════════════════════════════════════════════════════════════════════════

using System;
using System.Threading.Tasks;

using JobsLedger.Web.Api.Brokers.Pagination;
using JobsLedger.Web.Api.Models.Enums;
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
        [MemberData(nameof(SqlExceptionRetrieveAllUsersTestData))]
        public async Task ShouldThrowUserSqlExceptionOnRetrieveAllUsersIfSqlExceptionOccursAsync(
            int errorCode, string expectedKey, string expectedValue)
        {
            // given
            int skip = 0, take = 10;
            string validFirstName = "John", validFamilyName = "Doe", validPhoneNumber = "+61412345678", validEmail = "john.doe@example.com";
            EntityStatus? status = null;
            string sortField = "firstName", sortOrder = "asc";

            SqlException sqlException = CreateSqlException(errorCode, "Test error message");

            var expectedUserSqlException = new SqlModelException<User>(sqlException);
            expectedUserSqlException.UpsertDataList(key: expectedKey, value: expectedValue);
            var expectedUserServiceException = new DependencyException<User>(expectedUserSqlException);

            // Arrange mock to throw SqlException for SelectAllUsersAsync
            this.userManagementBrokerMock.Setup(broker =>
                broker.SelectAllUsersAsync(validFirstName, validFamilyName, validPhoneNumber, validEmail, status, skip, take, sortField, sortOrder))
                    .ThrowsAsync(sqlException);

            // when
            Task<PaginatedList<User>> retrieveAllUsersTask = this.userService.RetrieveAllUsersAsync(
                skip, take, validFirstName, validFamilyName, validPhoneNumber, validEmail, status, sortField, sortOrder);

            // then
            DependencyException<User> actualUserServiceException =
                await Assert.ThrowsAsync<DependencyException<User>>(async () => await retrieveAllUsersTask);

            Assert.Equal(expectedUserServiceException.Message, actualUserServiceException.Message);

            this.loggingBrokerMock.Verify(
                broker => broker.LogCritical(It.Is<Exception>(exception =>
                    SameValidationExceptionAs(exception, expectedUserServiceException))),
                        Times.Once);

            this.dateTimeBrokerMock.Verify(broker =>
                broker.GetCurrentDateTime(),
                    Times.Never);

            this.userManagementBrokerMock.Verify(broker =>
                broker.SelectAllUsersAsync(validFirstName, validFamilyName, validPhoneNumber, validEmail, status, skip, take, sortField, sortOrder),
                    Times.Once);

            this.userManagementBrokerMock.VerifyNoOtherCalls();
            this.dateTimeBrokerMock.VerifyNoOtherCalls();
            this.loggingBrokerMock.VerifyNoOtherCalls();
        }

        [Theory]
        [MemberData(nameof(ExceptionRetrieveAllUsersTestData))]
        public async Task ShouldThrowExpectedExceptionOnRetrieveAllUsersWhenSpecificExceptionOccurs(
            Exception thrownException, Type expectedExceptionType)
        {
            // given
            int skip = 0,
                take = 10;
            string firstName = "John",
                   familyName = "Doe",
                   phoneNumber = "+61412345678",
                   email = "john.doe@example.com";
            EntityStatus? status = null;
            string sortField = "firstName",
                   sortOrder = "asc";

            Exception expectedUserServiceException = thrownException switch
            {
                DbUpdateConcurrencyException => new DependencyException<User>(
                    new LockedModelException<User>(
                        new DbUpdateConcurrencyException("A concurrency conflict has occurred when updating user data."))),

                DbUpdateException => new DependencyException<User>(
                    new FailedStorageModelException<User>(
                        new DbUpdateException("An error occurred while updating the database. " +
                                              "Please try again, and if the problem persists, contact support."))),

                _ => new DependencyException<User>(new Exception("Generic error message")),
            };

            // Arrange mock to throw specific exception for RetrieveAllUsersAsync
            this.userManagementBrokerMock.Setup(broker =>
                broker.SelectAllUsersAsync(firstName, familyName, phoneNumber, email, status, skip, take, sortField, sortOrder))
                    .ThrowsAsync(thrownException);

            // when
            Task<PaginatedList<User>> retrieveAllUsersTask = this.userService.RetrieveAllUsersAsync(
                skip,
                take,
                firstName,
                familyName,
                phoneNumber,
                email,
                status,
                sortField,
                sortOrder);

            // then
            Exception actualUserServiceException = await Assert.ThrowsAsync(expectedExceptionType, () => retrieveAllUsersTask);

            Assert.Equal(expectedUserServiceException.Message, actualUserServiceException.Message);

            this.loggingBrokerMock.Verify(
                broker => broker.LogError(It.Is<Exception>(exception =>
                    SameValidationExceptionAs(exception, expectedUserServiceException))),
                        Times.Once);

            this.userManagementBrokerMock.Verify(broker =>
                broker.SelectAllUsersAsync(firstName, familyName, phoneNumber, email, status, skip, take, sortField, sortOrder),
                    Times.Once);

            this.userManagementBrokerMock.VerifyNoOtherCalls();
            this.loggingBrokerMock.VerifyNoOtherCalls();
        }
    }
}
