using System;
using System.Net;

namespace SFA.DAS.Assessor.Functions.Domain.Print.Exceptions
{
    /// <summary>
    /// The employer print request can never succeed by retrying (invalid request or certificate not found).
    /// </summary>
    public sealed class EmployerPrintPermanentFailureException : Exception
    {
        public EmployerPrintPermanentFailureException(HttpStatusCode? statusCode)
            : base($"The employer print request was rejected by the Assessor API with status {(statusCode.HasValue ? ((int)statusCode.Value).ToString() : "unknown")}.")
        {
            StatusCode = statusCode;
        }

        public HttpStatusCode? StatusCode { get; }
    }

    /// <summary>
    /// The employer print request failed for a technical reason and is expected to be retried.
    /// </summary>
    public sealed class EmployerPrintTechnicalFailureException : Exception
    {
        public EmployerPrintTechnicalFailureException(HttpStatusCode? statusCode, Exception innerException)
            : base($"The employer print request failed with {(statusCode.HasValue ? "status " + (int)statusCode.Value : "a transport failure")}.", innerException)
        {
            StatusCode = statusCode;
        }

        public HttpStatusCode? StatusCode { get; }
    }
}
