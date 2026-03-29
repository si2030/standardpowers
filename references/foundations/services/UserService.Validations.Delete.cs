// ══════════════════════════════════════════════════════════════════════════════
// STANDARDPOWERS REFERENCE: Foundation Service — Delete Validation
//
// PATTERNS DEMONSTRATED:
// • Minimal validation: Delete only needs two checks — ID not empty, entity
//   exists in storage. No field or audit validation required.
// • Direct throw (no ProcessValidations): both methods throw immediately
//   rather than accumulating errors — appropriate because each check is a
//   single pass/fail with no sibling rules to collect
// • NotFoundModelException<T>: same exception type for both "bad ID" and
//   "not in storage" — from the caller's perspective, the entity wasn't found
// • Contrast with Modify: Delete does not need to validate field content,
//   audit dates, or storage consistency — it only needs the entity to exist
//
// CARRY FORWARD: Minimal two-check pattern for Delete, direct-throw for
//   single-rule validations, NotFoundModelException for missing entities
// DO NOT CARRY: Entity names, specific ID types
//
// Source: JobsLedger.Web.Api — production Standard-compliant application
// ══════════════════════════════════════════════════════════════════════════════

using System;

using JobsLedger.Web.Api.Models.Exceptions;
using JobsLedger.Web.Api.Models.Users;

namespace JobsLedger.Web.Api.Services.Foundations.Users
{
    public partial class UserService
    {
        private static void ValidateUserIdIsNotEmptyOnDelete(Guid userId)
        {
            if (userId == Guid.Empty)
            {
                throw new NotFoundModelException<User>(userId);
            }
        }

        private static void ValidateStorageUserIsNotNullOnDelete(User storageUser, Guid userId)
        {
            if (storageUser is null)
            {
                throw new NotFoundModelException<User>(userId);
            }
        }
    }
}
