using System;
using System.Net;

namespace SFA.DAS.Assessor.Functions.ExternalApis.Assessor.Types
{
    public enum FirstPrintRequestOutcome
    {
        Accepted,
        Conflict,
        ValidationFailed,
        NotFound,
        TechnicalFailure
    }

    public class FirstPrintRequestResponse
    {
        public FirstPrintRequestOutcome Outcome { get; }
        public HttpStatusCode? StatusCode { get; }
        public Exception Error { get; }

        private FirstPrintRequestResponse(FirstPrintRequestOutcome outcome, HttpStatusCode? statusCode, Exception error)
        {
            Outcome = outcome;
            StatusCode = statusCode;
            Error = error;
        }

        public static FirstPrintRequestResponse FromStatusCode(HttpStatusCode statusCode)
        {
            var outcome = (int)statusCode switch
            {
                >= 200 and < 300 => FirstPrintRequestOutcome.Accepted,
                409 => FirstPrintRequestOutcome.Conflict,
                400 => FirstPrintRequestOutcome.ValidationFailed,
                404 => FirstPrintRequestOutcome.NotFound,
                _ => FirstPrintRequestOutcome.TechnicalFailure
            };

            return new FirstPrintRequestResponse(outcome, statusCode, null);
        }

        public static FirstPrintRequestResponse FromException(Exception error)
        {
            return new FirstPrintRequestResponse(FirstPrintRequestOutcome.TechnicalFailure, null, error);
        }
    }
}
