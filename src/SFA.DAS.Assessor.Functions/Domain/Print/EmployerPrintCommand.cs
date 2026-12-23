using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SFA.DAS.Assessor.Functions.Domain.Print.Exceptions;
using SFA.DAS.Assessor.Functions.Domain.Print.Interfaces;
using SFA.DAS.Assessor.Functions.ExternalApis.Assessor;
using SFA.DAS.Assessor.Functions.ExternalApis.Assessor.Types;
using SFA.DAS.Assessor.Functions.Infrastructure.Options.PrintCertificates;
using SFA.DAS.AssessorService.Messages.Events;

namespace SFA.DAS.Assessor.Functions.Domain.Print
{
    /// <summary>
    /// Requests the automatic first print of a certificate for configured employers when a passing outcome is recorded.
    /// Only identifiers and failure categories are logged, never delivery address details.
    /// </summary>
    public class EmployerPrintCommand : IEmployerPrintCommand
    {
        public const string PrintRequestedBy = "Employer";

        private readonly IAssessorServiceApiClient _assessorServiceApiClient;
        private readonly IOptions<EmployerPrintCertificatesOptions> _options;
        private readonly ILogger<EmployerPrintCommand> _logger;

        public EmployerPrintCommand(
            IAssessorServiceApiClient assessorServiceApiClient,
            IOptions<EmployerPrintCertificatesOptions> options,
            ILogger<EmployerPrintCommand> logger)
        {
            _assessorServiceApiClient = assessorServiceApiClient;
            _options = options;
            _logger = logger;
        }

        public async Task Execute(OutcomeRecordedEvent message, string messageId, int attempt)
        {
            if (message.Outcome != OutcomeType.Pass)
            {
                _logger.LogInformation(
                    "Employer print ignored for message {MessageId}, certificate {CertificateId}: outcome is {Outcome}",
                    messageId, message.CertificateId, message.Outcome);
                return;
            }

            if (!message.EmployerAccountId.HasValue || string.IsNullOrWhiteSpace(message.EmployerName))
            {
                _logger.LogInformation(
                    "Employer print ignored for message {MessageId}, certificate {CertificateId}: no employer account id or employer name",
                    messageId, message.CertificateId);
                return;
            }

            var accountId = message.EmployerAccountId.Value;

            // both the account id and the employer name must match; a match on only one of them is ignored
            var employer = _options.Value.Employers?.FirstOrDefault(e =>
                e.AccountId == accountId
                && string.Equals(e.EmployerName?.Trim(), message.EmployerName.Trim(), StringComparison.OrdinalIgnoreCase));

            if (employer == null)
            {
                _logger.LogInformation(
                    "Employer print ignored for message {MessageId}, certificate {CertificateId}: account {AccountId} and employer name combination is not configured",
                    messageId, message.CertificateId, accountId);
                return;
            }

            _logger.LogInformation(
                "Requesting employer print for message {MessageId}, certificate {CertificateId}, account {AccountId}, attempt {Attempt}",
                messageId, message.CertificateId, accountId, attempt);

            var result = await _assessorServiceApiClient.RequestFirstPrint(
                message.CertificateId,
                new FirstPrintRequest
                {
                    SendTo = FirstPrintSendTo.Employer,
                    PrintRequestedBy = PrintRequestedBy,
                    PrintRequestedAt = DateTime.UtcNow,
                    Address = new FirstPrintAddress
                    {
                        ContactName = employer.Address.ContactName,
                        ContactOrganisation = employer.Address.ContactOrganisation,
                        ContactAddLine1 = employer.Address.ContactAddLine1,
                        ContactAddLine2 = employer.Address.ContactAddLine2,
                        ContactAddLine3 = employer.Address.ContactAddLine3,
                        ContactAddLine4 = employer.Address.ContactAddLine4,
                        ContactPostCode = employer.Address.ContactPostCode
                    }
                });

            switch (result.Outcome)
            {
                case FirstPrintRequestOutcome.Accepted:
                    _logger.LogInformation(
                        "Employer print accepted for message {MessageId}, certificate {CertificateId}, account {AccountId}, attempt {Attempt}",
                        messageId, message.CertificateId, accountId, attempt);
                    return;

                case FirstPrintRequestOutcome.Conflict:
                    // expected when another print request was accepted first, or on a duplicate/retried event
                    _logger.LogInformation(
                        "Employer print not required for message {MessageId}, certificate {CertificateId}, account {AccountId}: " +
                        "a first print has already been requested or the certificate is not eligible (conflict)",
                        messageId, message.CertificateId, accountId);
                    return;

                case FirstPrintRequestOutcome.ValidationFailed:
                case FirstPrintRequestOutcome.NotFound:
                    _logger.LogError(
                        "Employer print permanently failed ({FailureCategory}, status {StatusCode}) for message {MessageId}, " +
                        "certificate {CertificateId}, account {AccountId}, attempt {Attempt}",
                        result.Outcome, (int?)result.StatusCode, messageId, message.CertificateId, accountId, attempt);
                    throw new EmployerPrintPermanentFailureException(result.StatusCode);

                default:
                    _logger.LogWarning(
                        result.Error,
                        "Employer print technical failure (status {StatusCode}) for message {MessageId}, " +
                        "certificate {CertificateId}, account {AccountId}, attempt {Attempt}",
                        (int?)result.StatusCode, messageId, message.CertificateId, accountId, attempt);
                    throw new EmployerPrintTechnicalFailureException(result.StatusCode, result.Error);
            }
        }
    }
}
