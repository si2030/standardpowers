// ══════════════════════════════════════════════════════════════════════════════
// STANDARDPOWERS REFERENCE: Foundation Service Tests — Logic: RetrieveAll (List/Paginated)
//
// PATTERNS DEMONSTRATED:
// • [Fact] single happy-path test for paginated retrieval
// • PaginatedList<T> return type — tests pagination wrapper, not raw lists
// • Multiple valid parameters (skip, take, filters, sort) — all passed through to broker
// • Broker verification with exact parameter values — ensures pass-through integrity
// • CreateRandomUsers(count) factory — generates a list of N random entities
// • VerifyNoOtherCalls on ALL mocks including unused ones (dateTime, logging)
//
// CARRY FORWARD: Paginated retrieval pattern, parameter pass-through verification,
//                list factory method, verify unused mocks are not called
// DO NOT CARRY: Entity names, filter field names, pagination specifics
//
// Source: JobsLedger.Web.Api.Tests.Unit — production Standard test suite
// ══════════════════════════════════════════════════════════════════════════════

using System.Collections.Generic;
using System.Threading.Tasks;

using FluentAssertions;

using JobsLedger.Web.Api.Brokers.Pagination;
using JobsLedger.Web.Api.Models.Enums;
using JobsLedger.Web.Api.Models.Users;

using Moq;

using Xunit;

namespace JobsLedger.Web.Api.Tests.Unit.Services.Foundations.Users
{
    public partial class UserServiceTests
    {
        [Fact]
        public async Task ShouldRetrieveAllUsersWhenParametersAreValidAsync()
        {
            // given
            int validSkip = 0;
            int validTake = 10;
            string validFirstName = "John";
            string validFamilyName = "Doe";
            string validPhoneNumber = "+61412345678";
            string validEmail = "john.doe@example.com";
            EntityStatus? validStatus = EntityStatus.Active;
            string validSortField = "firstName";
            string validSortOrder = "asc";

            List<User> retrievedUsers = CreateRandomUsers(validTake);
            var totalRecords = 20; // Example total records
            var paginatedUsers = new PaginatedList<User>(retrievedUsers, totalRecords, validSkip / validTake + 1, validTake);

            this.userManagementBrokerMock.Setup(broker =>
                broker.SelectAllUsersAsync(
                    validFirstName,
                    validFamilyName,
                    validPhoneNumber,
                    validEmail,
                    validStatus,
                    validSkip,
                    validTake,
                    validSortField,
                    validSortOrder))
                .ReturnsAsync(paginatedUsers);

            // when
            PaginatedList<User> actualPaginatedUsers = await this.userService.RetrieveAllUsersAsync(
                validSkip,
                validTake,
                validFirstName,
                validFamilyName,
                validPhoneNumber,
                validEmail,
                validStatus,
                validSortField,
                validSortOrder);

            // then
            actualPaginatedUsers.Should().BeEquivalentTo(paginatedUsers);

            this.userManagementBrokerMock.Verify(broker =>
                broker.SelectAllUsersAsync(
                    validFirstName,
                    validFamilyName,
                    validPhoneNumber,
                    validEmail,
                    validStatus,
                    validSkip,
                    validTake,
                    validSortField,
                    validSortOrder),
                Times.Once);

            this.dateTimeBrokerMock.VerifyNoOtherCalls();
            this.loggingBrokerMock.VerifyNoOtherCalls();
            this.userManagementBrokerMock.VerifyNoOtherCalls();
        }
    }
}
