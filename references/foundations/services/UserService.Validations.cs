// ══════════════════════════════════════════════════════════════════════════════
// STANDARDPOWERS REFERENCE: Foundation Service — ProcessValidations Helper
//
// PATTERNS DEMONSTRATED:
// • ProcessValidations: the reusable validation engine used by ALL validation
//   partial files — accepts an exception + array of (Rule, Parameter) tuples
// • dynamic Rule object with { Condition (bool), Message (string) } shape
// • Accumulates ALL failures into exception.Data via UpsertDataList before
//   throwing — users see every error at once, not one-at-a-time
// • ThrowIfContainsErrors(): only throws if at least one rule failed
// • Static method — no instance state needed, pure validation logic
// • Exception type is the caller's choice (ValidationModelException,
//   AuditValidationModelException, StorageValidationModelException, etc.)
// • Xeptions base library provides UpsertDataList and ThrowIfContainsErrors
//
// CARRY FORWARD: The ProcessValidations method signature and loop pattern,
//   dynamic Rule shape, accumulate-then-throw approach
// DO NOT CARRY: Entity names, Xeptions library dependency (adapt as needed)
//
// Source: JobsLedger.Web.Api — production Standard-compliant application
// ══════════════════════════════════════════════════════════════════════════════

using Xeptions;

namespace JobsLedger.Web.Api.Services.Foundations.Users
{
    public partial class UserService
    {
        // Common Validation Method (Handling all kinds of InvalidUserExceptions)
        private static void ProcessValidations(Xeption exception, params (dynamic Rule, string Parameter)[] validations)
        {
            foreach ((dynamic rule, string parameter) in validations)
            {
                if (rule.Condition)
                {
                    exception.UpsertDataList(
                        key: parameter,
                        value: rule.Message);
                }
            }
            exception.ThrowIfContainsErrors();
        }
    }
}
