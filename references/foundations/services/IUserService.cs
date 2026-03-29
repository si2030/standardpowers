// ══════════════════════════════════════════════════════════════════════════════
// STANDARDPOWERS REFERENCE: Foundation Service — Interface Contract
//
// PATTERNS DEMONSTRATED:
// • Standard verb naming: Register, RetrieveAll, RetrieveById, Modify, Remove
// • async ValueTask<T> return type for single-entity operations
// • async Task<PaginatedList<T>> for collection retrieval with pagination
// • Method signatures accept the model (User) or its identifier (Guid)
// • Optional filter/sort parameters with defaults on RetrieveAll
// • Interface lives in same namespace as implementation (Services.Foundations.Users)
//
// CARRY FORWARD: The verb naming convention, ValueTask return types, method
//   signature shapes (entity-in/entity-out, id-in/entity-out)
// DO NOT CARRY: Entity names, property names, specific filter parameters
//
// Source: JobsLedger.Web.Api — production Standard-compliant application
// ══════════════════════════════════════════════════════════════════════════════

using System;
using System.Threading.Tasks;

using JobsLedger.Web.Api.Brokers.Pagination;
using JobsLedger.Web.Api.Models.Enums;
using JobsLedger.Web.Api.Models.Users;

namespace JobsLedger.Web.Api.Services.Foundations.Users
{
    public interface IUserService
    {
        ValueTask<User> RegisterUserAsync(User user, string password);
        Task<PaginatedList<User>> RetrieveAllUsersAsync(
            int skip,
            int take,
            string firstName = null,
            string familyName = null,
            string phoneNumber = null,
            string email = null,
            EntityStatus? status = null,
            string sortField = null,
            string sortOrder = null);

        ValueTask<User> RetrieveUserByIdAsync(Guid userId);
        ValueTask<User> ModifyUserAsync(User user);
        ValueTask<User> RemoveUserByIdAsync(Guid userId);
    }
}
