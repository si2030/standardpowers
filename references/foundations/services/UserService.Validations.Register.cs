// ══════════════════════════════════════════════════════════════════════════════
// STANDARDPOWERS REFERENCE: Foundation Service — Register Validation
//
// PATTERNS DEMONSTRATED:
// • Circuit-breaking null check: ValidateUserIsNotNull throws immediately
//   (NullModelException) before any field-level validation — prevents NREs
// • Two validation phases: Field validations then Audit validations, each
//   with their own exception type (ValidationModelException vs
//   AuditValidationModelException)
// • Register-specific ID rule: ID must be DEFAULT (empty Guid) — server
//   assigns IDs, client must not send one
// • Register-specific audit rules: CreatedDate must be default (server sets
//   it), UpdatedDate must be null (never updated yet)
// • Each rule is a static method returning dynamic { Condition, Message }
// • Composite validators: IsMissingOrInvalidUserName checks both presence
//   AND format (email validation) with distinct error messages
// • ValidateFieldRules / ValidateAuditRules: thin wrappers that create the
//   correct exception type and delegate to ProcessValidations
//
// CARRY FORWARD: Null-check circuit breaker, two-phase validation (field
//   then audit), ID-must-be-default for Register, audit field defaults
// DO NOT CARRY: Entity names, specific field names, email/phone validators
//
// Source: JobsLedger.Web.Api — production Standard-compliant application
// ══════════════════════════════════════════════════════════════════════════════

using System;

using JobsLedger.Web.Api.Models.Exceptions;
using JobsLedger.Web.Api.Models.Users;
using JobsLedger.Web.Api.Services.Utilities;

namespace JobsLedger.Web.Api.Services.Foundations.Users
{
    public partial class UserService
    {
        #region Field validations
        private static void ValidateFieldsOnRegister(User user)
        {
            ValidateUserIsNotNullOnRegister(user);

            ValidateFieldRules(
                // ID Validation - Ensure it's default (e.g., empty for Guid)
                (Rule: IsIdDefault(user.Id, nameof(User.Id)), Parameter: nameof(User.Id)),

                // UserName and PhoneNumber Validations
                (Rule: IsMissingOrInvalidUserNameOnRegister(user.UserName, nameof(User.UserName)), Parameter: nameof(User.UserName)),
                (Rule: IsMissingOrInvalidPhoneNumberOnRegister(user.PhoneNumber, nameof(User.PhoneNumber)), Parameter: nameof(User.PhoneNumber)),

                // Other String Validations
                (Rule: IsInvalidStringOnRegister(user.FirstName, nameof(User.FirstName)), Parameter: nameof(User.FirstName)),
                (Rule: IsInvalidStringOnRegister(user.FamilyName, nameof(User.FamilyName)), Parameter: nameof(User.FamilyName)),
                (Rule: IsInvalidStringOnRegister(user.Address, nameof(User.Address)), Parameter: nameof(User.Address))
            );
        }

        private static void ValidateUserIsNotNullOnRegister(User user)
        {
            if (user is null)
            {
                throw new NullModelException<User>();
            }
        }

        private static dynamic IsIdDefault(Guid id, string fieldName)
        {
            bool isInvalid = id != Guid.Empty;
            string message = isInvalid ? $"{fieldName}: ID has a value but must be empty for registration" : "";
            return new { Condition = isInvalid, Message = message };
        }

        private static dynamic IsInvalidStringOnRegister(string text, string fieldName) => new
        {
            Condition = String.IsNullOrWhiteSpace(text),
            Message = $"{fieldName}: Text field is empty or whitespace but is required for registration"
        };

        private static dynamic IsMissingOrInvalidUserNameOnRegister(string userName, string fieldName)
        {
            bool isMissing = string.IsNullOrWhiteSpace(userName);
            bool isInvalidFormat = !isMissing && !ValidationUtilities.IsValidEmail(userName);
            bool isInvalid = isMissing || isInvalidFormat;
            string message = isInvalid ? (isMissing ? $"{fieldName} is required" : $"{fieldName}: UserName (email) format is invalid") : "";
            return new { Condition = isInvalid, Message = message };
        }

        private static dynamic IsMissingOrInvalidPhoneNumberOnRegister(string phoneNumber, string fieldName)
        {
            bool isMissing = string.IsNullOrWhiteSpace(phoneNumber);
            bool isInvalidFormat = !isMissing && !ValidationUtilities.IsValidPhoneNumber(phoneNumber);
            bool isInvalid = isMissing || isInvalidFormat;
            string message = isInvalid ? (isMissing ? $"{fieldName} is required" : $"{fieldName}: Phone number format is invalid") : "";
            return new { Condition = isInvalid, Message = message };
        }

        private static void ValidateFieldRulesOnRegister(params (dynamic Rule, string Parameter)[] validations)
        {
            var validationException = new ValidationModelException<User>();
            ProcessValidations(validationException, validations);
        }

        #endregion

        #region Audit validations

        private static void ValidateAuditFieldsOnRegister(User user)
        {
            ValidateAuditRulesOnRegister(
                // Created Date Validation - Ensure it's default
                (Rule: IsCreatedDateNotDefault(user.CreatedDate, nameof(User.CreatedDate)), Parameter: nameof(User.CreatedDate)),

                // Updated Date Validation - Ensure it's null
                (Rule: IsUpdatedDateNotNullForRegister(user.UpdatedDate, nameof(User.UpdatedDate)), Parameter: nameof(User.UpdatedDate))
            );
        }

        private static dynamic IsCreatedDateNotDefault(DateTimeOffset createdDate, string fieldName)
        {
            bool isInvalid = createdDate != DateTimeOffset.MinValue;
            string message = isInvalid ? $"{fieldName}: CreatedDate has a value and should not on register" : "";
            return new { Condition = isInvalid, Message = message };
        }

        private static dynamic IsUpdatedDateNotNullForRegister(DateTimeOffset? updatedDate, string fieldName)
        {
            bool isInvalid = updatedDate.HasValue;
            string message = isInvalid ? $"{fieldName}: Updated date must be null for new registration" : "";
            return new { Condition = isInvalid, Message = message };
        }

        private static void ValidateAuditRulesOnRegister(params (dynamic Rule, string Parameter)[] validations)
        {
            var auditValidationException = new AuditValidationModelException<User>();
            ProcessValidations(auditValidationException, validations);
        }

        #endregion
    }
}
