using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using SFA.DAS.Assessor.Functions.Domain.Print.Exceptions;
using SFA.DAS.Assessor.Functions.ExternalApis.Assessor;
using SFA.DAS.Assessor.Functions.ExternalApis.Assessor.Types;
using SFA.DAS.Assessor.Functions.Infrastructure.Options.PrintCertificates;
using SFA.DAS.AssessorService.Messages.Events;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;

namespace SFA.DAS.Assessor.Functions.UnitTests.Print.EmployerPrintCommand
{
    public class When_Execute_Called
    {
        private const long ConfiguredAccountId = 123456;
        private const string ConfiguredEmployerName = "Example employer";
        private const string MessageId = "message-id";

        private Domain.Print.EmployerPrintCommand _sut;
        private Mock<IAssessorServiceApiClient> _mockApiClient;
        private Mock<ILogger<Domain.Print.EmployerPrintCommand>> _mockLogger;

        [SetUp]
        public void Arrange()
        {
            _mockApiClient = new Mock<IAssessorServiceApiClient>();
            _mockLogger = new Mock<ILogger<Domain.Print.EmployerPrintCommand>>();

            var options = new EmployerPrintCertificatesOptions
            {
                Employers = new List<EmployerPrintEmployerOptions>
                {
                    new EmployerPrintEmployerOptions
                    {
                        AccountId = ConfiguredAccountId,
                        EmployerName = ConfiguredEmployerName,
                        Address = new EmployerPrintAddressOptions
                        {
                            ContactName = "Example recipient",
                            ContactOrganisation = "Example employer",
                            ContactAddLine1 = "Example address",
                            ContactAddLine2 = "Line 2",
                            ContactPostCode = "AB1 2CD"
                        }
                    }
                }
            };

            _sut = new Domain.Print.EmployerPrintCommand(
                _mockApiClient.Object, Options.Create(options), _mockLogger.Object);
        }

        private static OutcomeRecordedEvent CreateEvent(
            OutcomeType outcome = OutcomeType.Pass,
            long? accountId = ConfiguredAccountId,
            string employerName = ConfiguredEmployerName)
            => new OutcomeRecordedEvent
            {
                ApprenticeshipId = 1,
                AchievementDate = DateTime.UtcNow,
                Outcome = outcome,
                StandardName = "Standard",
                CertificateId = Guid.NewGuid(),
                EmployerAccountId = accountId,
                EmployerName = employerName
            };

        private Task Execute(OutcomeRecordedEvent message) => _sut.Execute(message, MessageId, 1);

        private void SetupApi(FirstPrintRequestResponse result)
        {
            _mockApiClient
                .Setup(a => a.RequestFirstPrint(It.IsAny<Guid>(), It.IsAny<FirstPrintRequest>()))
                .ReturnsAsync(result);
        }

        private void VerifyApiNotCalled() =>
            _mockApiClient.Verify(a => a.RequestFirstPrint(It.IsAny<Guid>(), It.IsAny<FirstPrintRequest>()), Times.Never);

        [Test]
        public async Task Then_FailOutcome_IsIgnored()
        {
            await Execute(CreateEvent(OutcomeType.Fail));

            VerifyApiNotCalled();
        }

        [Test]
        public async Task Then_EventWithoutEmployerAccountId_IsIgnored()
        {
            await Execute(CreateEvent(accountId: null));

            VerifyApiNotCalled();
        }

        [Test]
        public async Task Then_UnconfiguredEmployer_IsIgnored()
        {
            await Execute(CreateEvent(accountId: 999));

            VerifyApiNotCalled();
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        public async Task Then_EventWithoutEmployerName_IsIgnored(string employerName)
        {
            await Execute(CreateEvent(employerName: employerName));

            VerifyApiNotCalled();
        }

        [Test]
        public async Task Then_AccountIdMatchOnly_IsIgnored()
        {
            await Execute(CreateEvent(employerName: "Another employer"));

            VerifyApiNotCalled();
        }

        [Test]
        public async Task Then_EmployerNameMatchOnly_IsIgnored()
        {
            await Execute(CreateEvent(accountId: 999));

            VerifyApiNotCalled();
        }

        [Test]
        public async Task Then_EmployerNameIsComparedCaseInsensitively()
        {
            SetupApi(FirstPrintRequestResponse.FromStatusCode(HttpStatusCode.NoContent));

            await Execute(CreateEvent(employerName: "EXAMPLE EMPLOYER"));

            _mockApiClient.Verify(a => a.RequestFirstPrint(It.IsAny<Guid>(), It.IsAny<FirstPrintRequest>()), Times.Once);
        }

        [TestCase("  Example employer  ")]
        [TestCase("Example employer\t")]
        public async Task Then_EmployerNameIsComparedIgnoringSurroundingWhitespace(string employerName)
        {
            SetupApi(FirstPrintRequestResponse.FromStatusCode(HttpStatusCode.NoContent));

            await Execute(CreateEvent(employerName: employerName));

            _mockApiClient.Verify(a => a.RequestFirstPrint(It.IsAny<Guid>(), It.IsAny<FirstPrintRequest>()), Times.Once);
        }

        [Test]
        public async Task Then_ConfiguredEmployer_RequestsFirstPrintWithConfiguredAddress()
        {
            var message = CreateEvent();
            var before = DateTime.UtcNow;
            SetupApi(FirstPrintRequestResponse.FromStatusCode(HttpStatusCode.NoContent));

            await Execute(message);

            _mockApiClient.Verify(a => a.RequestFirstPrint(
                message.CertificateId,
                It.Is<FirstPrintRequest>(r =>
                    r.SendTo == FirstPrintSendTo.Employer &&
                    r.PrintRequestedBy == "Employer" &&
                    r.PrintRequestedAt >= before && r.PrintRequestedAt <= DateTime.UtcNow &&
                    r.Address.ContactName == "Example recipient" &&
                    r.Address.ContactOrganisation == "Example employer" &&
                    r.Address.ContactAddLine1 == "Example address" &&
                    r.Address.ContactAddLine2 == "Line 2" &&
                    r.Address.ContactPostCode == "AB1 2CD")),
                Times.Once);
        }

        [Test]
        public async Task Then_Conflict_CompletesWithoutThrowing()
        {
            SetupApi(FirstPrintRequestResponse.FromStatusCode(HttpStatusCode.Conflict));

            Func<Task> act = () => Execute(CreateEvent());

            await act.Should().NotThrowAsync();
        }

        [TestCase(HttpStatusCode.BadRequest)]
        [TestCase(HttpStatusCode.NotFound)]
        public async Task Then_PermanentFailure_ThrowsPermanentFailureException(HttpStatusCode statusCode)
        {
            SetupApi(FirstPrintRequestResponse.FromStatusCode(statusCode));

            Func<Task> act = () => Execute(CreateEvent());

            (await act.Should().ThrowAsync<EmployerPrintPermanentFailureException>())
                .Which.StatusCode.Should().Be(statusCode);
        }

        [TestCase(HttpStatusCode.InternalServerError)]
        [TestCase(HttpStatusCode.ServiceUnavailable)]
        [TestCase(HttpStatusCode.Unauthorized)]
        public async Task Then_ServerFailure_ThrowsTechnicalFailureException(HttpStatusCode statusCode)
        {
            SetupApi(FirstPrintRequestResponse.FromStatusCode(statusCode));

            Func<Task> act = () => Execute(CreateEvent());

            await act.Should().ThrowAsync<EmployerPrintTechnicalFailureException>();
        }

        [Test]
        public async Task Then_TransportFailure_ThrowsTechnicalFailureException()
        {
            SetupApi(FirstPrintRequestResponse.FromException(new HttpRequestException("boom")));

            Func<Task> act = () => Execute(CreateEvent());

            (await act.Should().ThrowAsync<EmployerPrintTechnicalFailureException>())
                .Which.InnerException.Should().BeOfType<HttpRequestException>();
        }
    }
}
