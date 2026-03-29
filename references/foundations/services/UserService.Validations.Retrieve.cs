// ══════════════════════════════════════════════════════════════════════════════
// STANDARDPOWERS REFERENCE: Foundation Service — Retrieve Validation
//
// PATTERNS DEMONSTRATED:
// • RetrieveById: two-step — validate ID not empty, then validate storage
//   result not null (NotFoundModelException for empty ID, StorageValidation
//   for null result)
// • RetrieveAll (paginated): validates pagination parameters (skip >= 0,
//   take > 0 and <= maxPageSize) plus optional filter string validity
// • PaginationValidationModelException: distinct exception type for
//   pagination-specific errors (caught by paginated TryCatch overload)
// • Optional parameter validation: IsStringValidOrNull / IsPhoneNumberValidOrNull
//   only validate format when the value is non-null (null = "no filter")
// • Instance method IsTakeInvalid: uses this.maxPageSize from config —
//   shows how validation rules can reference service-level state
// • ValidateRetrieve wrapper: creates StorageValidationModelException for
//   storage null-check (same pattern as Modify storage validation)
//
// CARRY FORWARD: Two-step retrieve validation (ID then storage), pagination
//   parameter validation pattern, optional-parameter-valid-or-null approach
// DO NOT CARRY: Entity names, specific filter fields, maxPageSize config key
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
        private static void ValidateUserIdIsNotEmptyOnRetrieve(Guid userId)
        {
            if (userId == Guid.Empty)
            {
                throw new NotFoundModelException<User>(userId);
            }
        }

        private static void ValidateStorageUserIsNotNullOnRetrieve(User storageUser, Guid userId)
        {
            ValidateRetrieve(
                 (Rule: IsUserNullForRetrieve(storageUser, userId),
                  Parameter: nameof(User))
             );
        }

        private static dynamic IsUserNullForRetrieve(User user, Guid userId) => new
        {
            Condition = user is null,
            Message = $"Couldn't find user with id: {userId} for retrieval."
        };

        private void ValidateRetrieveAllUsersParameters(
            string firstName,
            string familyName,
            string phoneNumber,
            string email,
            int skip,
            int take)
        {
            var validationException = new PaginationValidationModelException<User>();

            ProcessValidations(validationException,
                (Rule: IsSkipInvalid(skip), Parameter: nameof(skip)),
                (Rule: IsTakeInvalid(take), Parameter: nameof(take)),
                (Rule: IsStringValidOrNull(firstName), Parameter: nameof(firstName)),
                (Rule: IsStringValidOrNull(familyName), Parameter: nameof(familyName)),
                (Rule: IsPhoneNumberValidOrNull(phoneNumber), Parameter: nameof(phoneNumber)),
                (Rule: IsStringValidOrNull(email), Parameter: nameof(email))
            );
        }

        private static dynamic IsStringValidOrNull(string value) => new
        {
            Condition = !string.IsNullOrWhiteSpace(value) && IsStringInvalid(value).Condition,
            IsStringInvalid(value).Message
        };

        private static dynamic IsPhoneNumberValidOrNull(string phoneNumber) => new
        {
            Condition = !string.IsNullOrWhiteSpace(phoneNumber) && IsPhoneNumberInvalid(phoneNumber).Condition,
            IsPhoneNumberInvalid(phoneNumber).Message
        };

        private static dynamic IsStringInvalid(string value) => new
        {
            Condition = string.IsNullOrWhiteSpace(value),
            Message = "CounterValue cannot be null or empty."
        };

        private static dynamic IsSkipInvalid(int skip) => new
        {
            Condition = skip < 0,
            Message = "Skip parameter cannot be negative."
        };

        private dynamic IsTakeInvalid(int take) => new
        {
            Condition = take <= 0 || take > this.maxPageSize,
            Message = $"Take parameter must be greater than zero and less than or equal to {this.maxPageSize}."
        };

        private static dynamic IsPhoneNumberInvalid(string phoneNumber) => new
        {
            Condition = !string.IsNullOrWhiteSpace(phoneNumber) && !ValidationUtilities.IsValidPhoneNumber(phoneNumber),
            Message = "Provided phone number is not in a valid format."
        };
        private static void ValidatePagination(params (dynamic Rule, string Parameter)[] validations)
        {
            var paginationValidationException = new PaginationValidationModelException<User>();
            ProcessValidations(paginationValidationException, validations);
        }

        private static void ValidateRetrieve(params (dynamic Rule, string Parameter)[] validations)
        {
            var storageValidationException = new StorageValidationModelException<User>();
            ProcessValidations(storageValidationException, validations);
        }
    }
}
