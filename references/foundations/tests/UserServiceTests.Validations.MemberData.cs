// ══════════════════════════════════════════════════════════════════════════════
// STANDARDPOWERS REFERENCE: Foundation Service Tests — Validations MemberData
//
// PATTERNS DEMONSTRATED:
// • Centralised IEnumerable<object[]> providers — ONE file for ALL validation test data
// • Separate method per operation per concern:
//   - InvalidRegisterParameters (field-level for Register)
//   - InvalidRetrieveParameters (pagination for RetrieveAll)
//   - InvalidAuditParametersForRegister (audit for Register)
//   - InvalidModifyParameters (field-level for Modify)
//   - InvalidModifyAuditParameters (audit for Modify)
//   - InvalidStorageParameters (storage consistency for Modify)
// • Each method yields ONE invalid dimension at a time (all others valid)
// • Compound invalid cases at the end — tests multi-error accumulation
// • Valid baseline values declared at top of each method — invalid values vary per yield
// • DateTimeOffset edge cases: default, future, past, same-as-created, before-created
// • EntityStatus edge case: (EntityStatus)999 for undefined enum value
// • Pattern: null, empty string "", whitespace "   " for each string field
//
// CARRY FORWARD: Centralised MemberData file, one-dimension-at-a-time pattern,
//                compound cases at end, valid baseline + invalid variation approach,
//                null/empty/whitespace trifecta for strings, edge-case dates
// DO NOT CARRY: Entity names (User), field names, specific valid/invalid values
//
// NOTE: Source filename had typo "Valdiations" — corrected to "Validations" here
//
// Source: JobsLedger.Web.Api.Tests.Unit — production Standard test suite
// ══════════════════════════════════════════════════════════════════════════════

using System;
using System.Collections.Generic;

using JobsLedger.Web.Api.Models.Enums;
using JobsLedger.Web.Api.Models.Users;

namespace JobsLedger.Web.Api.Tests.Unit.Services.Foundations.Users
{
    public partial class UserServiceTests
    {
        // MemberData Section CRUD

        // Register Section
        public static IEnumerable<object[]> InvalidRegisterParameters()
        {
            Guid validId = Guid.Empty;
            string validUserName = "user@example.com";
            string validPhoneNumber = "0408303234";
            string validFirstName = "John";
            string validFamilyName = "Doe";
            string validAddress = "123 Main St";

            // Invalid Id
            yield return new object[] { Guid.NewGuid(), validUserName, validPhoneNumber, validFirstName, validFamilyName, validAddress };

            // Invalid UserName (Email)
            yield return new object[] { validId, null, validPhoneNumber, validFirstName, validFamilyName, validAddress };
            yield return new object[] { validId, "", validPhoneNumber, validFirstName, validFamilyName, validAddress };
            yield return new object[] { validId, "   ", validPhoneNumber, validFirstName, validFamilyName, validAddress };
            yield return new object[] { validId, "invalidEmail", validPhoneNumber, validFirstName, validFamilyName, validAddress };

            // Invalid PhoneNumber
            yield return new object[] { validId, validUserName, null, validFirstName, validFamilyName, validAddress };
            yield return new object[] { validId, validUserName, "", validFirstName, validFamilyName, validAddress };
            yield return new object[] { validId, validUserName, "   ", validFirstName, validFamilyName, validAddress };
            yield return new object[] { validId, validUserName, "invalidPhone", validFirstName, validFamilyName, validAddress };

            // Invalid FirstName
            yield return new object[] { validId, validUserName, validPhoneNumber, null, validFamilyName, validAddress };
            yield return new object[] { validId, validUserName, validPhoneNumber, "", validFamilyName, validAddress };
            yield return new object[] { validId, validUserName, validPhoneNumber, "   ", validFamilyName, validAddress };

            // Invalid FamilyName
            yield return new object[] { validId, validUserName, validPhoneNumber, validFirstName, null, validAddress };
            yield return new object[] { validId, validUserName, validPhoneNumber, validFirstName, "", validAddress };
            yield return new object[] { validId, validUserName, validPhoneNumber, validFirstName, "   ", validAddress };

            // Invalid Address
            yield return new object[] { validId, validUserName, validPhoneNumber, validFirstName, validFamilyName, null };
            yield return new object[] { validId, validUserName, validPhoneNumber, validFirstName, validFamilyName, "" };
            yield return new object[] { validId, validUserName, validPhoneNumber, validFirstName, validFamilyName, "   " };

            // Compound invalid cases
            yield return new object[] { Guid.NewGuid(), "invalidEmail", "invalidPhone", null, null, null };
        }

        // Retrieve Section
        public static IEnumerable<object[]> InvalidRetrieveParameters()
        {
            yield return new object[] { -1, 10, "", "Doe", "0408303234", "email@example.com" };
            yield return new object[] { 0, -10, "", "Doe", "0408303234", "email@example.com" };
            yield return new object[] { 0, 201, "", "Doe", "0408303234", "email@example.com" };
            yield return new object[] { 10, 10, "", "Doe", "123", "email@example.com" };
            yield return new object[] { -1, 201, "", "Doe", "123", "email@example.com" };
        }

        public static IEnumerable<object[]> InvalidAuditParametersForRegister()
        {
            DateTimeOffset nonDefaultDate = DateTimeOffset.UtcNow;
            DateTimeOffset? nullDate = null;

            yield return new object[] { nonDefaultDate, nullDate }; // Invalid: CreatedDate is set
            yield return new object[] { DateTimeOffset.MinValue, nonDefaultDate }; // Invalid: UpdatedDate is set

            // Both fields are invalid
            yield return new object[] { nonDefaultDate, nonDefaultDate };
        }

        // Modify Section
        public static IEnumerable<object[]> InvalidModifyParameters()
        {
            Guid validId = Guid.NewGuid();
            string validUserName = "user@example.com"; // Assuming this is a valid email format
            string validPhoneNumber = "0408303234";
            string validFirstName = "John";
            string validFamilyName = "Doe";
            EntityStatus validStatus = EntityStatus.Active;
            string validAddress = "123 Main St";

            // Invalid Id
            yield return new object[] { Guid.Empty, validUserName, validPhoneNumber, validFirstName, validFamilyName, validStatus, validAddress };

            // Invalid UserName(Email)
            yield return new object[] { validId, null, validPhoneNumber, validFirstName, validFamilyName, validStatus, validAddress };
            yield return new object[] { validId, "", validPhoneNumber, validFirstName, validFamilyName, validStatus, validAddress };
            yield return new object[] { validId, "invalidEmail", validPhoneNumber, validFirstName, validFamilyName, validStatus, validAddress };

            // Invalid PhoneNumber
            yield return new object[] { validId, validUserName, null, validFirstName, validFamilyName, validStatus, validAddress };
            yield return new object[] { validId, validUserName, "", validFirstName, validFamilyName, validStatus, validAddress };
            yield return new object[] { validId, validUserName, "invalidPhone", validFirstName, validFamilyName, validStatus, validAddress };

            //Invalid FirstName
            yield return new object[] { validId, validUserName, validPhoneNumber, null, validFamilyName, validStatus, validAddress };
            yield return new object[] { validId, validUserName, validPhoneNumber, "", validFamilyName, validStatus, validAddress };
            yield return new object[] { validId, validUserName, validPhoneNumber, "    ", validFamilyName, validStatus, validAddress };

            // Invalid FamilyName
            yield return new object[] { validId, validUserName, validPhoneNumber, validFirstName, null, validStatus, validAddress };
            yield return new object[] { validId, validUserName, validPhoneNumber, validFirstName, "", validStatus, validAddress };
            yield return new object[] { validId, validUserName, validPhoneNumber, validFirstName, "    ", validStatus, validAddress };

            // Invalid Status
            yield return new object[] { validId, validUserName, validPhoneNumber, validFirstName, validFamilyName, (EntityStatus)999, validAddress };

            // Invalid Address
            yield return new object[] { validId, validUserName, validPhoneNumber, validFirstName, validFamilyName, validStatus, null };
            yield return new object[] { validId, validUserName, validPhoneNumber, validFirstName, validFamilyName, validStatus, "" };
            yield return new object[] { validId, validUserName, validPhoneNumber, validFirstName, validFamilyName, validStatus, "    " };

            // Compound invalid cases
            yield return new object[] { Guid.Empty, "validUserName", null, "", "    ", (EntityStatus)999, "InvalidAddress" };
            yield return new object[] { validId, null, "invalidPhone", "    ", null, validStatus, "" };
        }

        public static IEnumerable<object[]> InvalidModifyAuditParameters()
        {
            DateTimeOffset validDate = DateTimeOffset.UtcNow.AddMinutes(-10);
            DateTimeOffset futureDate = DateTimeOffset.UtcNow.AddDays(1);
            DateTimeOffset defaultDate = default;

            yield return new object[] { defaultDate, null }; // Default CreatedDate
            yield return new object[] { futureDate, null }; // Future CreatedDate
            yield return new object[] { validDate, futureDate }; // Future UpdatedDate
            yield return new object[] { validDate, validDate }; // UpdatedDate same as CreatedDate
            yield return new object[] { validDate, validDate.AddMinutes(-1) }; // UpdatedDate before CreatedDate

            // Test multiple audit fields invalid
            yield return new object[] { defaultDate, futureDate };
        }

        public static IEnumerable<object[]> InvalidStorageParameters()
        {
            DateTimeOffset pastDate_1 = DateTimeOffset.UtcNow.AddDays(-10);
            DateTimeOffset pastDate_2 = DateTimeOffset.UtcNow.AddDays(-9);
            DateTimeOffset pastDate_3 = DateTimeOffset.UtcNow.AddDays(-8);
            DateTimeOffset futureDate = DateTimeOffset.UtcNow.AddDays(1);

            // Scenario: CreatedDate mismatch with storage record
            yield return new object[] { pastDate_1, pastDate_2, null, null };

            // Scenario: Both CreatedDate and UpdatedDate mismatch with storage record
            yield return new object[] { pastDate_1, futureDate, null, null };

            yield return new object[] { pastDate_1, pastDate_1, pastDate_2, pastDate_3 };
        }
    }
}
