using FluentAssertions;
using Moq;
using Moq.Protected;
using NUnit.Framework;
using SFA.DAS.Assessor.Functions.ExternalApis.Assessor.Types;
using System;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace SFA.DAS.Assessor.Functions.ExternalApis.UnitTests.AssessorServiceApi
{
    public class When_RequestFirstPrint_Called : AssessorServiceApiTestBase
    {
        private readonly Guid _certificateId = Guid.NewGuid();
        private int _calls;

        [SetUp]
        public override void Arrange()
        {
            base.Arrange();
            _calls = 0;
        }

        private static FirstPrintRequest CreateRequest() => new FirstPrintRequest
        {
            SendTo = FirstPrintSendTo.Employer,
            PrintRequestedBy = "Employer",
            Address = new FirstPrintAddress { ContactName = "Name", ContactAddLine1 = "Line 1", ContactPostCode = "AB1 2CD" }
        };

        private void SetupResponse(HttpStatusCode statusCode)
        {
            _mockHttpMessageHandler
                .Protected()
                .Setup<Task<HttpResponseMessage>>(
                    "SendAsync",
                    ItExpr.Is<HttpRequestMessage>(r =>
                        r.RequestUri.AbsolutePath == $"/api/v1/certificates/{_certificateId}/printrequest" && r.Method == HttpMethod.Put),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(() =>
                {
                    _calls++;
                    return new HttpResponseMessage { StatusCode = statusCode };
                });
        }

        [TestCase(HttpStatusCode.NoContent, FirstPrintRequestOutcome.Accepted)]
        [TestCase(HttpStatusCode.Conflict, FirstPrintRequestOutcome.Conflict)]
        [TestCase(HttpStatusCode.BadRequest, FirstPrintRequestOutcome.ValidationFailed)]
        [TestCase(HttpStatusCode.NotFound, FirstPrintRequestOutcome.NotFound)]
        [TestCase(HttpStatusCode.InternalServerError, FirstPrintRequestOutcome.TechnicalFailure)]
        [TestCase(HttpStatusCode.ServiceUnavailable, FirstPrintRequestOutcome.TechnicalFailure)]
        [TestCase(HttpStatusCode.Unauthorized, FirstPrintRequestOutcome.TechnicalFailure)]
        public async Task Then_ResponseIsClassified_AndRequestIsAttemptedOnce(HttpStatusCode statusCode, FirstPrintRequestOutcome expected)
        {
            SetupResponse(statusCode);

            var result = await _sut.RequestFirstPrint(_certificateId, CreateRequest());

            result.Outcome.Should().Be(expected);
            result.StatusCode.Should().Be(statusCode);
            _calls.Should().Be(1);
        }

        [Test]
        public async Task Then_SendTo_IsSerializedByName()
        {
            string body = null;
            _mockHttpMessageHandler
                .Protected()
                .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
                .Callback<HttpRequestMessage, CancellationToken>((r, token) => body = r.Content.ReadAsStringAsync(token).Result)
                .ReturnsAsync(new HttpResponseMessage { StatusCode = HttpStatusCode.NoContent });

            await _sut.RequestFirstPrint(_certificateId, CreateRequest());

            using var json = JsonDocument.Parse(body);
            json.RootElement.GetProperty("SendTo").GetString().Should().Be("Employer");
        }

        [Test]
        public async Task Then_TransportFailure_IsClassifiedAsTechnicalFailure()
        {
            _mockHttpMessageHandler
                .Protected()
                .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
                .ThrowsAsync(new HttpRequestException("connection refused"));

            var result = await _sut.RequestFirstPrint(_certificateId, CreateRequest());

            result.Outcome.Should().Be(FirstPrintRequestOutcome.TechnicalFailure);
            result.StatusCode.Should().BeNull();
            result.Error.Should().BeOfType<HttpRequestException>();
        }
    }
}
