// ══════════════════════════════════════════════════════════════════════════════
// STANDARDPOWERS REFERENCE: Foundation Service — Modify Validation
//
// PATTERNS DEMONSTRATED:
// • Three validation phases for Modify (vs two for Register):
//   1. Field validations — required fields, format checks, enum validity
//   2. Audit validations — CreatedDate not default, not future; UpdatedDate
//      not future, not same as/before CreatedDate (temporal consistency)
//   3. Storage validations — entity exists, CreatedDate/UpdatedDate match
//      storage record (optimistic concurrency without row versioning)
// • Modify-specific ID rule: ID must NOT be empty (opposite of Register)
// • Modify-specific status rule: enum must be a defined value
// • Storage consistency: inputUser dates must match storageUser dates —
//   detects stale client data (concurrent modification protection)
// • ValidateAgainstStorageUserOnModify: public method (used by main class)
//   chains null-check then date-match validations
// • Three exception types: ValidationModelException (field),
//   AuditValidationModelException (audit), StorageValidationModelException
//   (storage) — each wraps different ProcessValidations calls
// • ValidateFieldRules shared with Register (same exception type)
//
// CARRY FORWARD: Three-phase validation for Modify, storage date matching,
//   audit temporal checks, enum validation pattern
// DO NOT CARRY: Entity names, specific field names, EntityStatus values
//
// Source: JobsLedger.Web.Api — production Standard-compliant application
// ══════════════════════════════════════════════════════════════════════════════

using System;

using JobsLedger.Web.Api.Models.Enums;
using JobsLedger.Web.Api.Models.Exceptions;
using JobsLedger.Web.Api.Models.Users;
using JobsLedger.Web.Api.Services.Utilities;

namespace JobsLedger.Web.Api.Services.Foundations.Users
{
    public partial class UserService
    {
        #region Field validations
        private static void ValidateFieldsOnModify(User user)
        {
            ValidateUserIsNotNullOnModify(user);

            ValidateFieldRules(
                (Rule: IsInvalidIdOnModify(user.Id, nameof(User.Id)), Parameter: nameof(User.Id)),
                (Rule: IsMissingOrInvalidUserNameOnModify(user.UserName, nameof(User.UserName)), Parameter: nameof(User.UserName)),
                (Rule: IsMissingOrInvalidPhoneNumberOnModify(user.PhoneNumber, nameof(User.PhoneNumber)), Parameter: nameof(User.PhoneNumber)),
                (Rule: IsInvalidStringOnModify(user.FirstName, nameof(User.FirstName)), Parameter: nameof(User.FirstName)),
                (Rule: IsInvalidStringOnModify(user.FamilyName, nameof(User.FamilyName)), Parameter: nameof(User.FamilyName)),
                (Rule: IsInvalidStatus(user.Status, nameof(User.Status)), Parameter: nameof(User.Status)),
                (Rule: IsInvalidStringOnModify(user.Address, nameof(User.Address)), Parameter: nameof(User.Address))
            );
        }

        private static void ValidateUserIsNotNullOnModify(User user)
        {
            if (user is null)
            {
                throw new NullModelException<User>();
            }
        }

        private static dynamic IsInvalidIdOnModify(Guid id, string fieldName) => new
        {
            Condition = id == Guid.Empty,
            Message = $"{fieldName}: ID is empty but is required for modification"
        };

        private static dynamic IsMissingOrInvalidUserNameOnModify(string userName, string fieldName)
        {
            bool isMissing = string.IsNullOrWhiteSpace(userName);
            bool isInvalidFormat = !isMissing && !ValidationUtilities.IsValidEmail(userName);
            bool isInvalid = isMissing || isInvalidFormat;
            string message = isInvalid ? (isMissing ? $"{fieldName} is required" : $"{fieldName}: UserName (email) format is invalid") : "";
            return new { Condition = isInvalid, Message = message };
        }

        private static dynamic IsMissingOrInvalidPhoneNumberOnModify(string phoneNumber, string fieldName)
        {
            bool isMissing = string.IsNullOrWhiteSpace(phoneNumber);
            bool isInvalidFormat = !isMissing && !ValidationUtilities.IsValidPhoneNumber(phoneNumber);
            bool isInvalid = isMissing || isInvalidFormat;
            string message = isInvalid ? (isMissing ? $"{fieldName} is required" : $"{fieldName}: Phone number format is invalid") : "";
            return new { Condition = isInvalid, Message = message };
        }

        private static dynamic IsInvalidStringOnModify(string text, string fieldName) => new
        {
            Condition = String.IsNullOrWhiteSpace(text),
            Message = $"{fieldName}: Text field is empty or whitespace but is required for modification"
        };

        private static dynamic IsInvalidStatus(EntityStatus status, string fieldName)
        {
            bool isInvalid = !Enum.IsDefined(typeof(EntityStatus), status);
            string message = isInvalid ? $"{fieldName}: Status is undefined but is required for modification" : "";
            return new { Condition = isInvalid, Message = message };
        }

        private static void ValidateFieldRules(params (dynamic Rule, string Parameter)[] validations)
        {
            var validationException = new ValidationModelException<User>();
            ProcessValidations(validationException, validations);
        }

        #endregion

        # region Audit Validations
        private static void ValidateAuditFieldsOnModify(User user)
        {
            ValidateAuditRulesOnModify(
                (Rule: IsCreatedDateDefault(user.CreatedDate), Parameter: nameof(User.CreatedDate)),
                (Rule: IsCreatedDateInFuture(user.CreatedDate), Parameter: nameof(User.CreatedDate)),
                (Rule: IsUpdatedDateInFuture(user.UpdatedDate), Parameter: nameof(User.UpdatedDate)),
                (Rule: IsUpdatedDateSameAsCreatedDate(user.CreatedDate, user.UpdatedDate), Parameter: nameof(User.UpdatedDate)),
                (Rule: IsUpdatedDateBeforeCreatedDate(user.CreatedDate, user.UpdatedDate), Parameter: nameof(User.UpdatedDate))
            );
        }

        private static dynamic IsCreatedDateDefault(DateTimeOffset createdDate) => new
        {
            Condition = createdDate == DateTimeOffset.MinValue,
            Message = "CreatedDate: Created date is default (uninitialised)"
        };

        private static dynamic IsCreatedDateInFuture(DateTimeOffset createdDate) => new
        {
            Condition = createdDate > DateTimeOffset.Now,
            Message = "CreatedDate: Created date is in the future"
        };

        private static dynamic IsUpdatedDateInFuture(DateTimeOffset? updatedDate) => new
        {
            Condition = updatedDate.HasValue && updatedDate.Value > DateTimeOffset.Now,
            Message = "UpdatedDate: Previous updated date is in the future"
        };

        private static dynamic IsUpdatedDateSameAsCreatedDate(DateTimeOffset createdDate, DateTimeOffset? updatedDate) => new
        {
            Condition = updatedDate.HasValue && updatedDate.Value == createdDate,
            Message = "UpdatedDate: Previous updated date is the same as the created date"
        };

        private static dynamic IsUpdatedDateBeforeCreatedDate(DateTimeOffset createdDate, DateTimeOffset? updatedDate) => new
        {
            Condition = updatedDate.HasValue && updatedDate.Value < createdDate,
            Message = "UpdatedDate: Previous updated date is before the created date"
        };

        private static void ValidateAuditRulesOnModify(params (dynamic Rule, string Parameter)[] validations)
        {
            var auditValidationException = new AuditValidationModelException<User>();
            ProcessValidations(auditValidationException, validations);
        }

        #endregion

        #region ModifyStorageValidations - InvalidUserException
        private void ValidateStorageUserIsNotNullOnModify(User storageUser, Guid userId)
        {
            ValidateStorage(
                 (Rule: IsUserNullForModify(storageUser, userId),
                  Parameter: nameof(User))
             );
        }

        private static dynamic IsUserNullForModify(User user, Guid userId) => new
        {
            Condition = user is null,
            Message = $"Couldn't find user with id: {userId} for modification."
        };

        public void ValidateAgainstStorageUserOnModify(User inputUser, User storageUser)
        {
            ValidateStorageUserIsNotNullOnModify(storageUser, inputUser.Id);

            ValidateStorage(
                (Rule: ValidateCreatedDateMatchesStorageRecord(inputUser.CreatedDate, storageUser.CreatedDate), Parameter: nameof(User.CreatedDate)),
                (Rule: ValidateUpdatedDateMatchesStorageRecord(inputUser.UpdatedDate, storageUser.UpdatedDate), Parameter: nameof(User.UpdatedDate))
            );
        }

        private static dynamic ValidateCreatedDateMatchesStorageRecord(DateTimeOffset inputCreatedDate, DateTimeOffset storageCreatedDate)
        {
            return new
            {
                Condition = inputCreatedDate != storageCreatedDate,
                Message = "Created date mismatch with storage record"
            };
        }

        private static dynamic ValidateUpdatedDateMatchesStorageRecord(DateTimeOffset? inputUpdatedDate, DateTimeOffset? storageUpdatedDate)
        {
            return new
            {
                Condition = inputUpdatedDate != storageUpdatedDate,
                Message = "Updated date mismatch with storage record"
            };
        }

        private static void ValidateStorage(params (dynamic Rule, string Parameter)[] validations)
        {
            var storageValidationException = new StorageValidationModelException<User>();
            ProcessValidations(storageValidationException, validations);
        }

        #endregion
    }
}
