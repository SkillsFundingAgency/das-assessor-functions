using NServiceBus;
using NServiceBus.Transport;
using SFA.DAS.Assessor.Functions.Domain.Print.Exceptions;

namespace SFA.DAS.Assessor.Functions.Infrastructure
{
    internal static class EmployerPrintRecoverabilityPolicy
    {
        private static readonly TimeSpan[] RetryDelays =
        {
            TimeSpan.FromMinutes(1),
            TimeSpan.FromMinutes(5),
            TimeSpan.FromMinutes(15)
        };

        public static RecoverabilityAction Decide(RecoverabilityConfig config, ErrorContext context)
        {
            switch (context.Exception)
            {
                // permanent failures go straight to the error queue for operational handling
                case EmployerPrintPermanentFailureException:
                    return RecoverabilityAction.MoveToError(config.Failed.ErrorQueue);

                case EmployerPrintTechnicalFailureException:
                    var retries = context.DelayedDeliveriesPerformed;

                    if (retries >= RetryDelays.Length)
                    {
                        return RecoverabilityAction.MoveToError(config.Failed.ErrorQueue);
                    }

                    var jitterMultiplier = 0.8 + Random.Shared.NextDouble() * 0.4;
                    return RecoverabilityAction.DelayedRetry(RetryDelays[retries] * jitterMultiplier);

                default:
                    return DefaultRecoverabilityPolicy.Invoke(config, context);
            }
        }
    }
}
