// ══════════════════════════════════════════════════════════════════════════════
// STANDARDPOWERS REFERENCE: Foundation Service Tests — Logic: Remove (Delete)
//
// PATTERNS DEMONSTRATED:
// • [Fact] single happy-path test for the Remove operation
// • Remove requires TWO broker calls: SelectByIdAsync (fetch) + DeleteAsync (remove)
// • Verifies GetCurrentDateTime is NEVER called — delete has no timestamp logic
// • Times.Never assertion — proves certain broker methods are NOT invoked
// • userId extracted from random user — tests the ID-based lookup flow
// • VerifyNoOtherCalls on ALL mocks — even dateTimeBroker which was never called
//
// CARRY FORWARD: Select-then-delete pattern, Times.Never for unused brokers,
//                VerifyNoOtherCalls even on unused mocks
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
        public async Task ShouldDeleteUserAsync()
        {
            // given
            DateTimeOffset randomDateTime = GetRandomDateTime();
            DateTimeOffset dateTime = randomDateTime;

            User randomUser = CreateRandomUser();
            Guid userId = randomUser.Id;

            User storageUser = randomUser;
            User expectedUser = storageUser;
            string password = GetRandomPassword();

            //this.dateTimeBrokerMock.Setup(broker =>
            //    broker.GetCurrentDateTime())
            //        .Returns(dateTime);

            this.userManagementBrokerMock.Setup(broker =>
                broker.SelectUserByIdAsync(userId))
                    .ReturnsAsync(storageUser);

            this.userManagementBrokerMock.Setup(broker =>
                broker.DeleteUserAsync(storageUser))
                    .ReturnsAsync(expectedUser);

            // when
            User actualUser = await this.userService.RemoveUserByIdAsync(userId);

            // then
            actualUser.Should().BeEquivalentTo(expectedUser);

            this.dateTimeBrokerMock.Verify(broker =>
                            broker.GetCurrentDateTime(),
                                               Times.Never);

            this.userManagementBrokerMock.Verify(broker =>
                broker.SelectUserByIdAsync(userId),
                    Times.Once);

            this.userManagementBrokerMock.Verify(broker =>
                broker.DeleteUserAsync(storageUser),
                    Times.Once);

            this.userManagementBrokerMock.VerifyNoOtherCalls();
            this.loggingBrokerMock.VerifyNoOtherCalls();
            this.dateTimeBrokerMock.VerifyNoOtherCalls();
        }
    }
}
