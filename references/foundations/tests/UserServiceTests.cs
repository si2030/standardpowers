// ══════════════════════════════════════════════════════════════════════════════
// STANDARDPOWERS REFERENCE: Foundation Service Tests — Main Setup
//
// PATTERNS DEMONSTRATED:
// • Partial class hub — all test files share this single partial class declaration
// • Mock setup — IUserManagementBroker, IDateTimeBroker, ILoggingBroker via Moq
// • Real IConfiguration from appsettings.Testing.json (not mocked)
// • ObjectFiller (Tynamix) for random test data generation — realistic names, addresses, emails
// • CreateRandomUser() — factory method reused by ALL test files for consistent random entities
// • SameValidationExceptionAs() — deep comparison of exception Message + InnerException + Xeption.Data
// • SameExceptionAs() — simpler comparison for non-validation exceptions (Message + InnerException only)
// • GetRandomDateTime(), GetRandomPassword() — utility generators for test data variety
// • TestAddress helper class — structured random address generation via ObjectFiller
//
// CARRY FORWARD: Partial class hub pattern, mock setup structure, ObjectFiller configuration,
//                exception comparison utilities, random data factory methods
// DO NOT CARRY: Entity names (User), property names, specific filler config, phone format
//
// Source: JobsLedger.Web.Api.Tests.Unit — production Standard test suite
// ══════════════════════════════════════════════════════════════════════════════

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using JobsLedger.Web.Api.Brokers.DateTimes;
using JobsLedger.Web.Api.Brokers.Loggings;
using JobsLedger.Web.Api.Brokers.UserManagement;
using JobsLedger.Web.Api.Models.Enums;
using JobsLedger.Web.Api.Models.Users;
using JobsLedger.Web.Api.Services.Foundations.Users;

using Microsoft.Extensions.Configuration;

using Moq;

using Tynamix.ObjectFiller;

using Xeptions;
namespace JobsLedger.Web.Api.Tests.Unit.Services.Foundations.Users
{

    //[Collection("Test collection")]
    public partial class UserServiceTests
    {
        private readonly Mock<IUserManagementBroker> userManagementBrokerMock;
        private readonly Mock<IDateTimeBroker> dateTimeBrokerMock;
        private readonly Mock<ILoggingBroker> loggingBrokerMock;
        private readonly IUserService userService;

        public UserServiceTests()
        {
            // Mocks for other dependencies
            this.userManagementBrokerMock = new Mock<IUserManagementBroker>();
            this.dateTimeBrokerMock = new Mock<IDateTimeBroker>();
            this.loggingBrokerMock = new Mock<ILoggingBroker>();

            // Set up IConfiguration to read from appsettings.Testing.json
            var configurationBuilder = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.Testing.json", optional: false, reloadOnChange: true);

            IConfiguration configuration = configurationBuilder.Build();

            // Instantiate UserService with real configuration and mocks
            this.userService = new UserService(
                configuration,
                this.userManagementBrokerMock.Object,
                this.dateTimeBrokerMock.Object,
                this.loggingBrokerMock.Object);

            // Mock Setup for GetCurrentDateTime
            this.dateTimeBrokerMock.Setup(broker => broker.GetCurrentDateTime()).Returns(DateTimeOffset.UtcNow);
        }

        private static User CreateRandomUser()
        {
            var randomUser = CreateUserFiller().Create();

            randomUser.PhoneNumber = GenerateRandomPhoneNumber();
            randomUser.UserName = randomUser.PhoneNumber;

            Filler<string> emailFiller = new();

            emailFiller.Setup().OnType<string>().Use(new EmailAddresses(".au"));

            string randomEmail = emailFiller.Create();

            randomUser.UserName = randomEmail;

            return randomUser;
        }

        private static DateTimeOffset GetRandomDateTime() =>
            new DateTimeRange(earliestDate: new DateTime()).GetValue();

        private static List<User> CreateRandomUsers(int count)
        {
            return Enumerable.Range(0, count).Select(_ => CreateRandomUser()).ToList();
        }

        private static bool SameValidationExceptionAs(Exception actualException, Exception expectedException)
        {
            if (actualException.Message != expectedException.Message)
            {
                return false;
            }

            if (actualException.InnerException?.Message != expectedException.InnerException?.Message)
            {
                return false;
            }

            if (actualException.InnerException is Xeption actualXeption && expectedException.InnerException is Xeption expectedXeption)
            {
                return actualXeption.DataEquals(expectedXeption.Data);
            }

            return false;
        }

        private static bool SameExceptionAs(Exception actualException, Exception expectedException)
        {
            if (actualException.Message != expectedException.Message)
            {
                return false;
            }

            if (actualException.InnerException?.Message != expectedException.InnerException?.Message)
            {
                return false;
            }

            return true;
        }

        private static Filler<User> CreateUserFiller()
        {
            var address = CreateAddress();

            var dateInPast = DateTimeOffset.UtcNow.AddDays(-10);

            var filler = new Filler<User>();

            // User set for Modify.
            filler.Setup()
                .OnType<DateTimeOffset?>().Use(() => null)
                .OnType<DateTimeOffset>().Use(() => DateTimeOffset.UtcNow.AddDays(-10))
                .OnProperty(user => user.Id).Use(Guid.NewGuid())
                .OnProperty(user => user.FirstName).Use(new RealNames(NameStyle.FirstName))
                .OnProperty(user => user.FamilyName).Use(new RealNames(NameStyle.LastName))
                .OnProperty(user => user.Address).Use(address)
                .OnProperty(user => user.Status).Use(EntityStatus.Active) // Set status to Activated
                .OnProperty(user => user.UserContacts).IgnoreIt()
                .OnProperty(user => user.AddressGNAFId).IgnoreIt();

            return filler;
        }
        public static string CreateAddress()
        {
            Filler<TestAddress> pFiller = new();
            pFiller.Setup()
                .OnType<int>().Use(new IntRange(1, 38))
                .OnProperty(x => x.Street).Use(new StreetName())
                .OnProperty(x => x.City).Use(new CityName());

            TestAddress address = pFiller.Create();

            return (address.HouseNumber + " " + address.Street + ", " + address.City);
        }
        private static string GenerateRandomPhoneNumber()
        {
            var random = new Random();
            return $"04{random.Next(10, 100)} {random.Next(100, 1000)} {random.Next(100, 1000)}";
        }

        private static string GetRandomPassword()
        {
            var random = new Random();
            const string allowedChars = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ1234567890";
            const string specialChars = "!@#$%^&*";
            int passwordLength = random.Next(8, 16); // You can adjust the length as needed

            char[] chars = new char[passwordLength];
            chars[0] = specialChars[random.Next(specialChars.Length)]; // Ensure at least one special character

            for (int i = 1; i < passwordLength; i++)
            {
                chars[i] = allowedChars[random.Next(allowedChars.Length)];
            }
            return new string(chars);
        }
    }
    public class TestAddress
    {
        public int HouseNumber { get; set; }
        public string Street { get; set; }
        public string City { get; set; }
    }
}
