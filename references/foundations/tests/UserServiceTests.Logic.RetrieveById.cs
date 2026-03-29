// ══════════════════════════════════════════════════════════════════════════════
// STANDARDPOWERS REFERENCE: Foundation Service Tests — Logic: RetrieveById (Read Single)
//
// PATTERNS DEMONSTRATED:
// • [Fact] single happy-path test — simplest of all CRUD operations
// • Single broker call: SelectUserByIdAsync — no pre/post processing
// • inputUser/expectedUser aliasing — same object, different semantic names
// • BeEquivalentTo for full object comparison — no field exclusions needed
// • VerifyNoOtherCalls on ALL mocks — even unused dateTimeBroker and loggingBroker
//
// CARRY FORWARD: Simple retrieve pattern, alias naming convention,
//                verify all mocks even if they should not have been called
// DO NOT CARRY: Entity names (User), broker method names
//
// Source: JobsLedger.Web.Api.Tests.Unit — production Standard test suite
// ══════════════════════════════════════════════════════════════════════════════

using System;
using System.Threading.Tasks;

using FluentAssertions;

using JobsLedger.Web.Api.Models.Users;

using Moq;

using Xunit;

namespace JobsLedger.Web.Api.Tests.Unit.Services.Foundations.Users
{
    public partial class UserServiceTests
    {
        [Fact]
        public async Task ShouldRetrieveUserById()
        {
            //given
            DateTimeOffset randomDateTime = GetRandomDateTime();
            DateTimeOffset dateTime = randomDateTime;

            User randomUser = CreateRandomUser();
            User inputUser = randomUser;
            User expectedUser = randomUser;

            this.userManagementBrokerMock.Setup(broker =>
                broker.SelectUserByIdAsync(inputUser.Id))
                    .ReturnsAsync(inputUser);

            //when
            User actualUser = await this.userService.RetrieveUserByIdAsync(inputUser.Id);

            //then
            actualUser.Should().BeEquivalentTo(expectedUser);

            this.userManagementBrokerMock.Verify(broker =>
                broker.SelectUserByIdAsync(inputUser.Id), Times.Once);

            this.userManagementBrokerMock.VerifyNoOtherCalls();
            this.loggingBrokerMock.VerifyNoOtherCalls();
            this.dateTimeBrokerMock.VerifyNoOtherCalls();
        }
    }
}
