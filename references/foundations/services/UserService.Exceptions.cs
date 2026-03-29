// ══════════════════════════════════════════════════════════════════════════════
// STANDARDPOWERS REFERENCE: Foundation Service — Exception Handling (TryCatch)
//
// PATTERNS DEMONSTRATED:
// • Private delegate types for each return shape (ReturningUserFunction,
//   ReturningPaginatedUserFunction) enabling TryCatch overloads
// • TryCatch wraps ALL public methods — the single exception boundary
// • Exception mapping hierarchy (most specific → least specific):
//   - NullModelException, ServiceException, NotFoundModelException → Validation
//   - DuplicateKeyException → wrapped in DuplicateKeyModelException → Dependency
//   - SqlException → wrapped in SqlModelException, switched by error code → Critical
//   - DbUpdateConcurrencyException → LockedModelException → Dependency
//   - DbUpdateException → FailedStorageModelException → Dependency
//   - catch-all Exception → Validation (safe fallback)
// • SQL error code switch: 1205 (deadlock), 1222 (lock timeout), 547 (FK),
//   2627 (unique constraint), 2601 (truncation) — each gets a human message
// • UpsertDataList attaches structured error data to exception
// • Three log-and-wrap helpers: CreateAndLogValidationException,
//   CreateAndLogCriticalSqlException, CreateAndLogDependencyException
// • Second TryCatch overload for paginated returns with same pattern
//
// CARRY FORWARD: The delegate+TryCatch pattern, exception wrapping hierarchy,
//   SQL error code mapping, three severity levels (validation/dependency/critical)
// DO NOT CARRY: Entity names, specific error messages
//
// Source: JobsLedger.Web.Api — production Standard-compliant application
// ══════════════════════════════════════════════════════════════════════════════

using System;
using System.Threading.Tasks;

using EFxceptions.Models.Exceptions;

using JobsLedger.Web.Api.Brokers.Pagination;
using JobsLedger.Web.Api.Models.Exceptions;
using JobsLedger.Web.Api.Models.Users;

using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace JobsLedger.Web.Api.Services.Foundations.Users
{
    public partial class UserService
    {
        private delegate ValueTask<User> ReturningUserFunction();
        private delegate Task<PaginatedList<User>> ReturningPaginatedUserFunction();

        private async ValueTask<User> TryCatch(ReturningUserFunction returningUserFunction)
        {
            try
            {
                return await returningUserFunction();
            }
            catch (NullModelException<User> nullModelException)
            {
                throw CreateAndLogValidationException(nullModelException);
            }
            catch (ServiceException<User> UserValidationException)
            {
                throw CreateAndLogValidationException(UserValidationException);
            }
            catch (NotFoundModelException<User> notFoundUserException)
            {
                throw CreateAndLogValidationException(notFoundUserException);
            }
            catch (DuplicateKeyException duplicateKeyException)
            {
                var UserDuplicateKeyException = new DuplicateKeyModelException<User>(duplicateKeyException);
                throw CreateAndLogDependencyException(UserDuplicateKeyException);
            }
            catch (SqlException sqlException)
            {
                var userSqlException = new SqlModelException<User>(sqlException);

                switch (sqlException.Number)
                {
                    case 1205:
                        userSqlException.UpsertDataList(
                            key: "ForeignKeyConstraintViolationException",
                            value: $"User data locked by another process (Error code: {sqlException.Number}). Please try again later.");
                        break;
                    case 1222:
                        userSqlException.UpsertDataList(
                            key: "DeadlockException",
                            value: $"Deadlock occurred during user operation (Error code: {sqlException.Number}). Please retry.");
                        break;
                    case 547:
                        userSqlException.UpsertDataList(
                            key: "ForeignKeyConstraintViolationException",
                            value: $"Foreign key constraint violation occurred (Error code: {sqlException.Number}).");
                        break;
                    case 2627:
                        userSqlException.UpsertDataList(
                            key: "UniqueConstraintViolationException",
                            value: $"Unique constraint violation occurred. Duplicate data detected. (Error code: {sqlException.Number}).");
                        break;
                    case 2601:
                        userSqlException.UpsertDataList(
                            key: "DataTruncationException",
                            value: $"Data provided was truncated during user operation (Error code: {sqlException.Number}).");
                        break;
                    default:
                        userSqlException.UpsertDataList(
                            key: "SqlException",
                            value: $"An error occurred while accessing user data (Error code: {sqlException.Number}).");
                        break;
                }
                throw CreateAndLogCriticalSqlException(userSqlException);
            }
            catch (DbUpdateConcurrencyException dbUpdateConcurrencyException)
            {
                var lockedUserException = new LockedModelException<User>(dbUpdateConcurrencyException);
                throw CreateAndLogDependencyException(lockedUserException);
            }
            catch (DbUpdateException dbUpdateException)
            {
                var failedUserStorageException = new FailedStorageModelException<User>(dbUpdateException);
                throw CreateAndLogDependencyException(failedUserStorageException);
            }
            catch (Exception exception)
            {
                throw CreateAndLogValidationException(exception);
            }
        }

        private async Task<PaginatedList<User>> TryCatch(ReturningPaginatedUserFunction function)
        {
            try
            {
                return await function();
            }
            catch (PaginationValidationModelException<User> invalidPaginationException)
            {
                throw CreateAndLogValidationException(invalidPaginationException);
            }
            catch (SqlException sqlException)
            {
                var userSqlException = new SqlModelException<User>(sqlException);

                switch (sqlException.Number)
                {
                    case 2627:
                        userSqlException.UpsertDataList(
                            key: "UniqueConstraintViolationException",
                            value: $"Unique constraint violation occurred. Duplicate data detected. (Error code: {sqlException.Number}).");
                        break;
                    case 2601:
                        userSqlException.UpsertDataList(
                            key: "DataTruncationException",
                            value: $"Data provided was truncated during user operation (Error code: {sqlException.Number}).");
                        break;
                    default:
                        userSqlException.UpsertDataList(
                            key: "SqlException",
                            value: $"An error occurred while accessing user data (Error code: {sqlException.Number}).");
                        break;
                }
                throw CreateAndLogCriticalSqlException(userSqlException);
            }
            catch (DbUpdateConcurrencyException dbUpdateConcurrencyException)
            {
                // Then handle DbUpdateConcurrencyException
                var lockedUserException = new LockedModelException<User>(dbUpdateConcurrencyException);
                throw CreateAndLogDependencyException(lockedUserException);
            }
            catch (DbUpdateException dbUpdateException)
            {
                // Then handle DbUpdateException
                var failedUserStorageException = new FailedStorageModelException<User>(dbUpdateException);
                throw CreateAndLogDependencyException(failedUserStorageException);
            }
            catch (Exception exception)
            {
                throw CreateAndLogValidationException(exception);
            }
        }

        private ServiceException<User> CreateAndLogValidationException(Exception exception)
        {
            var userServiceException = new ServiceException<User>(exception);
            this.logger.LogError(userServiceException);

            return userServiceException;
        }
        private DependencyException<User> CreateAndLogCriticalSqlException(Exception exception)
        {
            var userDependencyException = new DependencyException<User>(exception);
            this.logger.LogCritical(userDependencyException);

            return userDependencyException;
        }

        private DependencyException<User> CreateAndLogDependencyException(Exception exception)
        {
            var userDependencyException = new DependencyException<User>(exception);
            this.logger.LogError(userDependencyException);

            return userDependencyException;
        }
    }
}
