// ══════════════════════════════════════════════════════════════════════════════
// STANDARDPOWERS REFERENCE: Foundation Service — Main Partial Class
//
// PATTERNS DEMONSTRATED:
// • partial class with IService interface implementation
// • Constructor DI: broker dependencies (storage, datetime, logging) + config
// • Every public method wraps its body in TryCatch() — no exceptions leak
// • Validation-first: ValidateFields then ValidateAuditFields before any work
// • Register: sets server-side fields (CreatedDate, Status) after validation
// • Retrieve: validate ID → fetch from broker → validate storage result
// • Modify: validate input → fetch storage → validate against storage →
//   set UpdatedDate → update → log changed properties via reflection
// • Remove: validate ID → fetch storage → validate existence → delete
// • GetChangedProperties() helper uses reflection for audit logging
// • #region grouping by CRUD verb for readability
// • Broker method naming: InsertAsync, SelectByIdAsync, UpdateAsync, DeleteAsync
//
// CARRY FORWARD: TryCatch wrapping, validation-before-work ordering,
//   server-side timestamp/status assignment, change detection pattern
// DO NOT CARRY: Entity names, property names, specific broker interfaces
//
// Source: JobsLedger.Web.Api — production Standard-compliant application
// ══════════════════════════════════════════════════════════════════════════════

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using JobsLedger.Web.Api.Brokers.DateTimes;
using JobsLedger.Web.Api.Brokers.Loggings;
using JobsLedger.Web.Api.Brokers.Pagination;
using JobsLedger.Web.Api.Brokers.UserManagement;
using JobsLedger.Web.Api.Models.Enums;
using JobsLedger.Web.Api.Models.Users;

using Microsoft.Extensions.Configuration;

namespace JobsLedger.Web.Api.Services.Foundations.Users
{
    public partial class UserService : IUserService
    {
        private readonly int maxPageSize;
        private readonly IUserManagementBroker userManagementBroker;
        private readonly IDateTimeBroker dateTimeBroker;
        private readonly ILoggingBroker logger;

        public UserService(
            IConfiguration configuration,
            IUserManagementBroker userManagementBroker,
            IDateTimeBroker dateTimeBroker,
            ILoggingBroker loggingBroker)
        {
            this.maxPageSize = configuration.GetValue<int>("PaginationSettings:MaxPageSize");
            this.userManagementBroker = userManagementBroker;
            this.dateTimeBroker = dateTimeBroker;
            this.logger = loggingBroker;
        }

        #region Register

        public ValueTask<User> RegisterUserAsync(User user, string password) =>
            TryCatch(async () =>
            {
                ValidateFieldsOnRegister(user);
                ValidateAuditFieldsOnRegister(user);

                // Set the createdDate and status here
                user.CreatedDate = this.dateTimeBroker.GetCurrentDateTime();
                user.Status = EntityStatus.Active; // Setting status to Activated by default

                User registeredUser = await this.userManagementBroker.InsertUserAsync(user, password);

                // Log the new user registration
                this.logger.LogNew(user.Id, nameof(User), "New user registered");

                return registeredUser;
            });

        #endregion

        #region Retrieve

        public ValueTask<User> RetrieveUserByIdAsync(Guid userId) =>
        TryCatch(async () =>
        {
            ValidateUserIdIsNotEmptyOnRetrieve(userId);

            User maybeUser = await this.userManagementBroker.SelectUserByIdAsync(userId);

            ValidateStorageUserIsNotNullOnRetrieve(maybeUser, userId);

            return maybeUser;
        });

        public async Task<PaginatedList<User>> RetrieveAllUsersAsync(
                int skip,
                int take,
                string firstName = null,
                string familyName = null,
                string phoneNumber = null,
                string email = null,
                EntityStatus? status = null,
                string sortField = null,
                string sortOrder = null) =>
            await TryCatch(async () =>
            {
                ValidateRetrieveAllUsersParameters(
                    firstName,
                    familyName,
                    phoneNumber,
                    email,
                    skip,
                    take);

                return await this.userManagementBroker.SelectAllUsersAsync(
                    firstName,
                    familyName,
                    phoneNumber,
                    email,
                    status,
                    skip,
                    take,
                    sortField,
                    sortOrder);
            });

        #endregion

        #region Modify

        public ValueTask<User> ModifyUserAsync(User user) =>
        TryCatch(async () =>
        {
            ValidateFieldsOnModify(user); // Field-level validations
            ValidateAuditFieldsOnModify(user);  // Audit validations

            User maybeUser = await this.userManagementBroker.SelectUserByIdAsync(user.Id);
            ValidateStorageUserIsNotNullOnModify(maybeUser, user.Id);
            ValidateAgainstStorageUserOnModify(inputUser: user, storageUser: maybeUser);

            // Use IDateTimeBroker for getting the current time
            user.UpdatedDate = this.dateTimeBroker.GetCurrentDateTime();

            User updatedUser = await this.userManagementBroker.UpdateUserAsync(user);

            var changedProperties = GetChangedProperties(maybeUser, user);
            bool isFirstUpdate = maybeUser.UpdatedDate == null;
            string changedPropertiesString = string.Join(", ", changedProperties);
            string updateInfo = isFirstUpdate ? "first update" : "subsequent update";

            // Log the update after it is successfully performed
            this.logger.LogUpdate(user.Id, nameof(User), updateInfo, changedPropertiesString);

            return updatedUser;
        });

        #endregion

        #region Remove

        public ValueTask<User> RemoveUserByIdAsync(Guid userId) =>
        TryCatch(async () =>
        {
            ValidateUserIdIsNotEmptyOnDelete(userId);

            User maybeUser = await this.userManagementBroker.SelectUserByIdAsync(userId);

            ValidateStorageUserIsNotNullOnDelete(maybeUser, userId);

            return await this.userManagementBroker.DeleteUserAsync(maybeUser);
        });

        #endregion

        #region Helpers

        private static List<string> GetChangedProperties(User storageUser, User user)
        {
            var changedProperties = new List<string>();

            foreach (var property in typeof(User).GetProperties())
            {
                var oldValue = property.GetValue(storageUser);
                var newValue = property.GetValue(user);

                if (!Equals(oldValue, newValue))
                {
                    changedProperties.Add(property.Name);
                }
            }

            return changedProperties;
        }
        #endregion
    }
}
