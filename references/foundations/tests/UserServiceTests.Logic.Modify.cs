// ══════════════════════════════════════════════════════════════════════════════
// STANDARDPOWERS REFERENCE: Foundation Service Tests — Logic: Modify (Update)
//
// PATTERNS DEMONSTRATED:
// • [Fact] single happy-path test for the Modify operation
// • Given-When-Then with inline comments explaining each phase
// • Modify requires TWO broker calls: SelectByIdAsync (fetch existing) + UpdateAsync
// • FluentAssertions Excluding() — excludes auto-set fields (UpdatedDate) from comparison
// • Separate assertion for auto-set fields (UpdatedDate.Should().Be(expectedDateTime))
// • Verify each broker method individually with Times.Once
// • VerifyNoOtherCalls on ALL mocks — non-negotiable for isolation
// • LogUpdate verification — auditing is part of the happy path
//
// CARRY FORWARD: Two-step modify pattern (select then update), field exclusion in assertions,
//                separate assertion for service-set fields, logging verification
// DO NOT CARRY: Entity names (User), specific field names, logging method signatures
//
// Source: JobsLedger.Web.Api.Tests.Unit — production Standard test suite
// ══════════════════════════════════════════════════════════════════════════════

using System;
using System.Threading.Tasks;

using FluentAssertions;

using JobsLedger.Web.Api.Models.Users;

using Moq;

using Xunit;
// Happy Path. This is the path where the test is expected to pass.

namespace JobsLedger.Web.Api.Tests.Unit.Services.Foundations.Users
{
    public partial class UserServiceTests
    {
        [Fact]
        public async Task ShouldModifyUserAsync()
        {
            // Given
            var inputedUser = CreateRandomUser();
            inputedUser.UpdatedDate = null; // Indicates it has never been modified
            Guid userId = inputedUser.Id;
            var expectedDateTime = DateTimeOffset.UtcNow;

            this.dateTimeBrokerMock.Setup(broker => broker.GetCurrentDateTime())
                .Returns(expectedDateTime);

            this.userManagementBrokerMock.Setup(broker =>
                broker.SelectUserByIdAsync(userId))
                .ReturnsAsync(inputedUser);

            this.userManagementBrokerMock.Setup(broker =>
                broker.UpdateUserAsync(inputedUser))
                .ReturnsAsync(inputedUser);

            this.loggingBrokerMock.Setup(broker =>
                broker.LogUpdate(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()));

            // When
            User actualUser = await this.userService.ModifyUserAsync(inputedUser);

            // Then
            actualUser.Should().BeEquivalentTo(inputedUser, options => options
                .Excluding(user => user.UpdatedDate)); // Exclude UpdatedDate from comparison

            actualUser.UpdatedDate.Should().Be(expectedDateTime); // Assert that UpdatedDate is set to the mocked current date and time

            this.dateTimeBrokerMock.Verify(
                broker => broker.GetCurrentDateTime(),
                    Times.Once); // Verify that GetCurrentDateTime was called once

            this.loggingBrokerMock.Verify(
                broker => broker.LogUpdate(
                    It.IsAny<Guid>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>()),
                Times.Once);

            this.userManagementBrokerMock.Verify(
                broker => broker.SelectUserByIdAsync(userId),
                    Times.Once);

            this.userManagementBrokerMock.Verify(
                broker => broker.UpdateUserAsync(inputedUser),
                    Times.Once);

            this.userManagementBrokerMock.VerifyNoOtherCalls();
            this.dateTimeBrokerMock.VerifyNoOtherCalls();
            this.loggingBrokerMock.VerifyNoOtherCalls();
        }
    }
}
