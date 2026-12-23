using NServiceBus;
using SFA.DAS.Assessor.Functions.Domain.Print.Interfaces;
using SFA.DAS.AssessorService.Messages.Events;

namespace SFA.DAS.Assessor.Functions.Functions.Print
{
    /// <summary>
    /// Handles <see cref="OutcomeRecordedEvent"/> to request the automatic first print of a certificate for configured employers.
    /// This is a best-effort process which is independent of any other subscriber to the same event.
    /// Failures are thrown as employer print exceptions so that the recoverability policy can decide whether to retry.
    /// </summary>
    public class EmployerPrintFunction : IHandleMessages<OutcomeRecordedEvent>
    {
        private readonly IEmployerPrintCommand _command;

        public EmployerPrintFunction(IEmployerPrintCommand command)
        {
            _command = command;
        }

        public Task Handle(OutcomeRecordedEvent message, IMessageHandlerContext context)
        {
            var attempt = context.MessageHeaders.TryGetValue(Headers.DelayedRetries, out var retries)
                && int.TryParse(retries, out var delayedRetries)
                    ? delayedRetries + 1
                    : 1;

            return _command.Execute(message, context.MessageId, attempt);
        }
    }
}
