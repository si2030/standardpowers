// ══════════════════════════════════════════════════════════════════════════════
// STANDARDPOWERS REFERENCE: Foundation Service Tests — Validations: Register
//
// PATTERNS DEMONSTRATED:
// • THREE validation tiers in one file: Basic (null check), Field-Level, Audit-Level
// • [Fact] for null/circuit-breaker check — NullModelException wraps in ServiceException
// • [Theory]+[MemberData] for field-level — InvalidRegisterParameters drives all combos
// • [Theory]+[MemberData] for audit-level — InvalidAuditParametersForRegister
// • ValidationModelException<T>.AddData() — accumulates multiple validation errors per field
// • Conditional AddData — test mirrors the service's validation logic exactly
// • AuditValidationModelException<T> — separate exception type for audit field violations
// • Circuit-breaking: null check throws BEFORE any broker call (Times.Never on all brokers)
// • SameValidationExceptionAs — deep comparison including Xeption.Data dictionary
// • LogError verified with predicate: It.Is<Exception>(ex => SameValidationExceptionAs(...))
//
// CARRY FORWARD: Three-tier validation (null, field, audit), [Fact] for null guard,
//                [Theory]+[MemberData] for parameterised validation, AddData accumulation,
//                circuit-breaking verification (Times.Never), exception type hierarchy
// DO NOT CARRY: Entity names (User), field names, specific validation messages
//
// Source: JobsLedger.Web.Api.Tests.Unit — production Standard test suite
// ══════════════════════════════════════════════════════════════════════════════

using System;
using System.Threading.Tasks;

using JobsLedger.Web.Api.Models.Exceptions;
using JobsLedger.Web.Api.Models.Users;
using JobsLedger.Web.Api.Services.Utilities;

using Moq;

using Xunit;

namespace JobsLedger.Web.Api.Tests.Unit.Services.Foundations.Users
{
    // What should happen, where it should happen, when it should happen.
    public partial class UserServiceTests
    {
        // Basic Validations.
        [Fact]
        public async Task ShouldThrowValidationExceptionOnRegisterWhenUserIsNullAndLogItAsync()
        {
            // given
            User invalidUser = null; // Setting invalid user as null

            var nullUserException = new NullModelException<User>();

            // Wrap it in a UserServiceException
            var expectedUserServiceException = new ServiceException<User>(nullUserException);

            // when
            ValueTask<User> registerUserTask = this.userService.RegisterUserAsync(invalidUser, It.IsAny<string>());

            // then
            ServiceException<User> actualUserServiceException =
                await Assert.ThrowsAsync<ServiceException<User>>(() => registerUserTask.AsTask());

            Assert.Equal(expectedUserServiceException.Message, actualUserServiceException.Message);

            this.dateTimeBrokerMock.Verify(broker =>
                broker.GetCurrentDateTime(),
                    Times.Never);

            this.loggingBrokerMock.Verify(broker =>
                broker.LogError(It.Is<Exception>(exception =>
                    SameValidationExceptionAs(exception, expectedUserServiceException))),
                        Times.Once);

            this.userManagementBrokerMock.Verify(broker =>
                broker.UpdateUserAsync(It.IsAny<User>()),
                    Times.Never);

            this.userManagementBrokerMock.VerifyNoOtherCalls();
            this.dateTimeBrokerMock.VerifyNoOtherCalls();
            this.loggingBrokerMock.VerifyNoOtherCalls();
        }

        // Field-Level Validations
        [Theory]
        [MemberData(nameof(InvalidRegisterParameters))]
        public async Task ShouldThrowValidationExceptionOnRegisterWhenUserIsInvalidAndLogItAsync(
            Guid id, string userName, string phoneNumber, string firstName, string familyName, string address)
        {
            // given
            var invalidUser = new User
            {
                Id = id,
                UserName = userName,
                PhoneNumber = phoneNumber,
                FirstName = firstName,
                FamilyName = familyName,
                Address = address,
            };

            var userValidationException = new ValidationModelException<User>();

            // Add validation errors conditionally
            if (id != Guid.Empty)
            {
                userValidationException.AddData(key: nameof(User.Id), values: "Id: ID has a value but must be empty for registration");
            }

            if (string.IsNullOrWhiteSpace(userName))
            {
                userValidationException.AddData(key: nameof(User.UserName), values: "UserName is required");
            }
            else if (!ValidationUtilities.IsValidEmail(userName))
            {
                userValidationException.AddData(key: nameof(User.UserName), values: "UserName: UserName (email) format is invalid");
            }

            if (string.IsNullOrWhiteSpace(phoneNumber))
            {
                userValidationException.AddData(key: nameof(User.PhoneNumber), values: "PhoneNumber is required");
            }
            else if (!ValidationUtilities.IsValidPhoneNumber(phoneNumber))
            {
                userValidationException.AddData(key: nameof(User.PhoneNumber), values: "PhoneNumber: Phone number format is invalid");
            }

            if (string.IsNullOrWhiteSpace(firstName))
            {
                userValidationException.AddData(key: nameof(User.FirstName), values: "FirstName: Text field is empty or whitespace but is required for registration");
            }

            if (string.IsNullOrWhiteSpace(familyName))
            {
                userValidationException.AddData(key: nameof(User.FamilyName), values: "FamilyName: Text field is empty or whitespace but is required for registration");
            }

            if (string.IsNullOrWhiteSpace(address))
            {
                userValidationException.AddData(key: nameof(User.Address), values: "Address: Text field is empty or whitespace but is required for registration");
            }

            var expectedUserServiceException = new ServiceException<User>(userValidationException);

            // when
            ValueTask<User> registerUserTask = this.userService.RegisterUserAsync(invalidUser, It.IsAny<string>());

            // then
            ServiceException<User> actualUserServiceException =
                await Assert.ThrowsAsync<ServiceException<User>>(() => registerUserTask.AsTask());

            Assert.Equal(expectedUserServiceException.Message, actualUserServiceException.Message);

            this.dateTimeBrokerMock.Verify(broker =>
                broker.GetCurrentDateTime(),
                    Times.Never);

            this.loggingBrokerMock.Verify(
                broker => broker.LogError(It.Is<Exception>(exception =>
                    SameValidationExceptionAs(exception, expectedUserServiceException))),
                        Times.Once);

            this.userManagementBrokerMock.Verify(broker =>
                broker.InsertUserAsync(It.IsAny<User>(), It.IsAny<string>()),
                    Times.Never);

            this.dateTimeBrokerMock.VerifyNoOtherCalls();
            this.loggingBrokerMock.VerifyNoOtherCalls();
            this.userManagementBrokerMock.VerifyNoOtherCalls();
        }

        // Audit-Level Validations
        [Theory]
        [MemberData(nameof(InvalidAuditParametersForRegister))]
        public async Task ShouldThrowValidationExceptionOnRegisterWhenAuditFieldsAreInvalidAndLogItAsync(
            DateTimeOffset createdDate,
            DateTimeOffset? updatedDate)
        {
            // given
            var invalidUser = CreateRandomUser();
            invalidUser.Id = Guid.Empty; // Ensuring ID is empty
            invalidUser.CreatedDate = createdDate;
            invalidUser.UpdatedDate = updatedDate;

            var auditValidationException = new AuditValidationModelException<User>();

            if (createdDate != DateTimeOffset.MinValue)
            {
                auditValidationException.AddData(nameof(User.CreatedDate), "CreatedDate: CreatedDate has a value and should not on register");
            }

            if (updatedDate.HasValue)
            {
                auditValidationException.AddData(nameof(User.UpdatedDate), "UpdatedDate: Updated date must be null for new registration");
            }

            var expectedUserServiceException = new ServiceException<User>(auditValidationException);

            // when
            ValueTask<User> registerUserTask = this.userService.RegisterUserAsync(invalidUser, It.IsAny<string>());

            // then
            ServiceException<User> actualUserServiceException =
                await Assert.ThrowsAsync<ServiceException<User>>(() => registerUserTask.AsTask());

            Assert.Equal(expectedUserServiceException.Message, actualUserServiceException.Message);

            this.dateTimeBrokerMock.Verify(broker =>
                broker.GetCurrentDateTime(),
                    Times.Never);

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
    }
}
