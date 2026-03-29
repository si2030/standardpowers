// ══════════════════════════════════════════════════════════════════════════════
// STANDARDPOWERS REFERENCE: Foundation Service Tests — Logic: Register (Create)
//
// PATTERNS DEMONSTRATED:
// • [Fact] single test — Logic tests have exactly ONE happy-path test per operation
// • Given-When-Then structure with explicit comments separating each phase
// • Random data via CreateRandomUser() — no hardcoded test values
// • Mock setup for broker methods (InsertUserAsync, GetCurrentDateTime)
// • FluentAssertions BeEquivalentTo for deep object comparison
// • Verify broker calls with Times.Once — each broker method called exactly once
// • VerifyNoOtherCalls on ALL three mocks — ensures no unintended side effects
// • inputUser/storageUser/expectedUser aliasing — shows data flow through layers
//
// CARRY FORWARD: [Fact] for logic, Given-When-Then, VerifyNoOtherCalls on every mock,
//                random data factories, BeEquivalentTo assertion
// DO NOT CARRY: Entity names (User), broker method names, specific field setup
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
        public async Task ShouldRegisterUserAsync()
        {
            // given
            DateTimeOffset randomDateTime = GetRandomDateTime();
            DateTimeOffset dateTime = randomDateTime;

            User newUser = CreateRandomUser();
            newUser.Id = Guid.Empty;
            newUser.CreatedDate = default;

            User inputUser = newUser;
            User storageUser = newUser;
            User expectedUser = storageUser;
            string password = GetRandomPassword();

            this.dateTimeBrokerMock.Setup(broker =>
                broker.GetCurrentDateTime())
                    .Returns(dateTime);

            this.userManagementBrokerMock.Setup(broker =>
                broker.InsertUserAsync(inputUser, password))
                    .ReturnsAsync(storageUser);

            // when
            User registeredUser = await this.userService.RegisterUserAsync(newUser, password);

            // then
            registeredUser.Should().BeEquivalentTo(expectedUser);

            this.dateTimeBrokerMock.Verify(broker =>
                broker.GetCurrentDateTime(),
                    Times.Once);

            this.loggingBrokerMock.Verify(broker =>
                broker.LogNew(
                    It.IsAny<Guid>(),
                    It.Is<string>(s => s == "User"),
                    It.Is<string>(s => s == "New user registered")),
                Times.Once);

            this.userManagementBrokerMock.Verify(broker =>
                broker.InsertUserAsync(inputUser, password),
                    Times.Once);

            this.dateTimeBrokerMock.VerifyNoOtherCalls();
            this.userManagementBrokerMock.VerifyNoOtherCalls();
            this.loggingBrokerMock.VerifyNoOtherCalls();
        }
    }
}
