// ══════════════════════════════════════════════════════════════════════════════
// STANDARDPOWERS REFERENCE: Foundation Service Tests — Validations: Modify
//
// PATTERNS DEMONSTRATED:
// • FIVE validation tiers for Modify: Basic (null), Field-Level, Audit-Level,
//   Storage-Null (not found), Storage-Consistency (data mismatch)
// • [Fact] for null guard — circuit-breaks before any broker call
// • [Theory]+[MemberData(nameof(InvalidModifyParameters))] — field validation combos
// • [Theory]+[MemberData(nameof(InvalidModifyAuditParameters))] — audit date validation
// • [Fact] for storage-null — SelectByIdAsync returns null, proves "not found" path
// • [Theory]+[MemberData(nameof(InvalidStorageParameters))] — storage consistency checks
// • DeepClone — creates storage copy with different dates to simulate stale-data detection
// • Dictionary<string, List<string>> for multi-error accumulation (audit validation)
// • StorageValidationModelException<T> — separate type for storage-layer validation
// • Modify validation is the MOST COMPLEX — more tiers than any other CRUD operation
// • AddError helper — local utility for building error dictionaries
//
// CARRY FORWARD: Five-tier modify validation, DeepClone for storage mismatch tests,
//                StorageValidationModelException, null-storage check as [Fact],
//                storage-consistency as [Theory]+[MemberData]
// DO NOT CARRY: Entity names (User), field names, specific validation messages, AddError helper
//
// Source: JobsLedger.Web.Api.Tests.Unit — production Standard test suite
// ══════════════════════════════════════════════════════════════════════════════

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using Force.DeepCloner;

using JobsLedger.Web.Api.Models.Enums;
using JobsLedger.Web.Api.Models.Exceptions;
using JobsLedger.Web.Api.Models.Users;
using JobsLedger.Web.Api.Services.Utilities;

using Moq;

using Xunit;

namespace JobsLedger.Web.Api.Tests.Unit.Services.Foundations.Users
{
    public partial class UserServiceTests
    {
        // What should happen, where it should happen, when it should happen.

        // Basic Validations.
        [Fact]
        public async Task ShouldThrowValidationExceptionOnModifyWhenUserIsNullAndLogItAsync()
        {
            // given
            User InvalidUser = null; // Set user to an invalid value

            var nullUserException = new NullModelException<User>();

            var expectedUserServiceException = new ServiceException<User>(nullUserException);

            // when
            ValueTask<User> modifyUserTask = this.userService.ModifyUserAsync(InvalidUser);

            // then
            ServiceException<User> actualUserServiceException =
                await Assert.ThrowsAsync<ServiceException<User>>(() => modifyUserTask.AsTask());

            Assert.Equal(expectedUserServiceException.Message, actualUserServiceException.Message);

            this.dateTimeBrokerMock.Verify(broker =>
                broker.GetCurrentDateTime(),
                    Times.Never);

            this.loggingBrokerMock.Verify(
                broker => broker.LogError(It.Is<Exception>(exception =>
                    SameValidationExceptionAs(exception, expectedUserServiceException))),
                        Times.Once);

            this.userManagementBrokerMock.Verify(broker =>
                broker.SelectUserByIdAsync(It.IsAny<Guid>()),
                    Times.Never);

            this.dateTimeBrokerMock.Verify(broker =>
                broker.GetCurrentDateTime(),
                    Times.Never);

            this.userManagementBrokerMock.VerifyNoOtherCalls();
            this.dateTimeBrokerMock.VerifyNoOtherCalls();
            this.loggingBrokerMock.VerifyNoOtherCalls();
        }

        // Field-Level Validations
        [Theory]
        [MemberData(nameof(InvalidModifyParameters))]
        public async Task ShouldThrowValidationExceptionOnModifyWhenUserIsInvalidAndLogItAsync(
            Guid id,
            string userName,
            string phoneNumber,
            string firstName,
            string familyName,
            EntityStatus status,
            string address)
        {
            // given
            var invalidUser = CreateRandomUser();
            invalidUser.UpdatedDate = DateTimeOffset.UtcNow; // Mock GetCurrentDateTime to return a recent date-time

            // Modify randomUser based on the provided parameters
            invalidUser.Id = id;
            invalidUser.UserName = userName;
            invalidUser.PhoneNumber = phoneNumber;
            invalidUser.FirstName = firstName;
            invalidUser.FamilyName = familyName;
            invalidUser.Status = status;
            invalidUser.Address = address;

            var userValidationException = new ValidationModelException<User>();

            // Add validation errors conditionally
            if (id == Guid.Empty)
            {
                userValidationException.AddData(key: nameof(User.Id), values: "Id: ID is empty but is required for modification");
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
                userValidationException.AddData(key: nameof(User.FirstName), values: "FirstName: Text field is empty or whitespace but is required for modification");
            }

            if (string.IsNullOrWhiteSpace(familyName))
            {
                userValidationException.AddData(key: nameof(User.FamilyName), values: "FamilyName: Text field is empty or whitespace but is required for modification");
            }

            if (!Enum.IsDefined(typeof(EntityStatus), status))
            {
                userValidationException.AddData(key: nameof(User.Status), values: "Status: Status is undefined but is required for modification");
            }

            if (string.IsNullOrWhiteSpace(address))
            {
                userValidationException.AddData(key: nameof(User.Address), values: "Address: Text field is empty or whitespace but is required for modification");
            }

            var expectedUserServiceException = new ServiceException<User>(userValidationException);

            // when
            ValueTask<User> modifyUserTask = this.userService.ModifyUserAsync(invalidUser);

            // then
            ServiceException<User> actualUserServiceException =
                await Assert.ThrowsAsync<ServiceException<User>>(() => modifyUserTask.AsTask());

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

        // Tests focused on validating the CreatedDate field.

        [Theory]
        [MemberData(nameof(InvalidModifyAuditParameters))]
        public async Task ShouldThrowValidationExceptionOnModifyWhenAuditFieldsAreInvalidAndLogItAsync(
            DateTimeOffset createdDate, DateTimeOffset? updatedDate)
        {
            // given
            var randomUser = CreateRandomUser();
            randomUser.CreatedDate = createdDate;
            randomUser.UpdatedDate = updatedDate;

            var auditErrors = new Dictionary<string, List<string>>();

            if (createdDate == default)
            {
                AddError(auditErrors, nameof(User.CreatedDate), "CreatedDate: Created date is default (uninitialised)");
            }

            if (createdDate > DateTimeOffset.Now)
            {
                AddError(auditErrors, nameof(User.CreatedDate), "CreatedDate: Created date is in the future");
            }

            if (updatedDate.HasValue && updatedDate.Value > DateTimeOffset.Now)
            {
                AddError(auditErrors, nameof(User.UpdatedDate), "UpdatedDate: Previous updated date is in the future");
            }

            if (updatedDate.HasValue && updatedDate.Value == createdDate)
            {
                AddError(auditErrors, nameof(User.UpdatedDate), "UpdatedDate: Previous updated date is the same as the created date");
            }

            if (updatedDate.HasValue && updatedDate.Value < createdDate)
            {
                AddError(auditErrors, nameof(User.UpdatedDate), "UpdatedDate: Previous updated date is before the created date");
            }

            var auditValidationException = new AuditValidationModelException<User>();
            foreach (var key in auditErrors.Keys)
            {
                auditValidationException.AddData(key, auditErrors[key].ToArray());
            }

            var expectedUserServiceException = new ServiceException<User>(auditValidationException);

            // when
            ValueTask<User> modifyUserTask = this.userService.ModifyUserAsync(randomUser);

            // then
            ServiceException<User> actualUserServiceException =
                await Assert.ThrowsAsync<ServiceException<User>>(() => modifyUserTask.AsTask());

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

        private static void AddError(Dictionary<string, List<string>> errors, string key, string message)
        {
            if (!errors.ContainsKey(key))
            {
                errors[key] = new List<string>();
            }

            errors[key].Add(message);
        }

        // Storage Consistency Validations.

        [Fact]
        public async Task ShouldThrowStorageValidationExceptionOnModifyWhenStorageUserIsNullAndLogItAsync()
        {
            // given
            DateTimeOffset currentDateTime = this.dateTimeBrokerMock.Object.GetCurrentDateTime();
            User validUser = CreateRandomUser();

            // Set CreatedDate and UpdatedDate
            validUser.CreatedDate = currentDateTime.AddDays(-20);
            validUser.UpdatedDate = currentDateTime.AddDays(-10);

            User nullStorageUser = null;

            var storageUserValidationException = new StorageValidationModelException<User>();

            storageUserValidationException.AddData(
                key: nameof(validUser.Id),
                values: $"Couldn't find user with id: {validUser.Id} for modification.");

            var expectedUserServiceException = new ServiceException<User>(storageUserValidationException);

            this.userManagementBrokerMock.Setup(broker =>
                broker.SelectUserByIdAsync(validUser.Id))
                    .ReturnsAsync(nullStorageUser);

            this.dateTimeBrokerMock.Setup(broker =>
                broker.GetCurrentDateTime())
                    .Returns(currentDateTime);

            // when
            ValueTask<User> modifyUserTask = this.userService.ModifyUserAsync(validUser);

            // then
            ServiceException<User> actualUserServiceException =
                await Assert.ThrowsAsync<ServiceException<User>>(() => modifyUserTask.AsTask());

            Assert.Equal(expectedUserServiceException.Message, actualUserServiceException.Message);

            this.dateTimeBrokerMock.Verify(broker =>
                broker.GetCurrentDateTime(),
                    Times.Once);

            this.userManagementBrokerMock.Verify(broker =>
                broker.SelectUserByIdAsync(validUser.Id),
                    Times.Once);

            this.loggingBrokerMock.Verify(broker => broker.LogError(
                It.Is<Exception>(exception =>
                    SameExceptionAs(exception, expectedUserServiceException))),
                        Times.Once);

            this.loggingBrokerMock.VerifyNoOtherCalls();
            this.userManagementBrokerMock.VerifyNoOtherCalls();
            this.dateTimeBrokerMock.VerifyNoOtherCalls();
        }

        [Theory]
        [MemberData(nameof(InvalidStorageParameters))]
        public async Task ShouldThrowValidationExceptionOnModifyWhenStorageFieldsAreInvalidAndLogItAsync(
            DateTimeOffset inputCreatedDate,
            DateTimeOffset storageCreatedDate,
            DateTimeOffset? inputUpdatedDate,
            DateTimeOffset? storageUpdatedDate)
        {
            // given
            var randomUser = CreateRandomUser();
            randomUser.CreatedDate = inputCreatedDate;
            randomUser.UpdatedDate = inputUpdatedDate;

            var invalidUser = randomUser;

            var storageUser = invalidUser.DeepClone();
            storageUser.CreatedDate = storageCreatedDate;
            storageUser.UpdatedDate = storageUpdatedDate;

            var storageValidationException = new StorageValidationModelException<User>();

            if (inputCreatedDate != storageCreatedDate)
            {
                storageValidationException.AddData(
                    nameof(User.CreatedDate),
                    "Created date mismatch with storage record");
            }

            if (inputUpdatedDate != storageUpdatedDate)
            {
                storageValidationException.AddData(
                    nameof(User.UpdatedDate),
                    "Updated date mismatch with storage record");
            }

            var expectedUserServiceException = new ServiceException<User>(storageValidationException);

            // Setup mocks
            this.userManagementBrokerMock.Setup(broker =>
                broker.SelectUserByIdAsync(invalidUser.Id))
                    .ReturnsAsync(storageUser);

            // when
            ValueTask<User> modifyUserTask = this.userService.ModifyUserAsync(randomUser);

            // then
            ServiceException<User> actualUserServiceException =
                await Assert.ThrowsAsync<ServiceException<User>>(() => modifyUserTask.AsTask());

            Assert.Equal(expectedUserServiceException.Message, actualUserServiceException.Message);

            this.dateTimeBrokerMock.Verify(broker =>
                broker.GetCurrentDateTime(),
                    Times.Never);

            this.loggingBrokerMock.Verify(
                broker => broker.LogError(It.Is<Exception>(exception =>
                    SameValidationExceptionAs(exception, expectedUserServiceException))),
                        Times.Once);

            // Verify that SelectUserByIdAsync was called with the correct UserId
            this.userManagementBrokerMock.Verify(broker =>
                broker.SelectUserByIdAsync(invalidUser.Id),
                Times.Once);

            this.dateTimeBrokerMock.VerifyNoOtherCalls();
            this.loggingBrokerMock.VerifyNoOtherCalls();
            this.userManagementBrokerMock.VerifyNoOtherCalls();
        }
    }
}
