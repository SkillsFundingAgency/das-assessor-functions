using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using NServiceBus;

namespace SFA.DAS.Assessor.Functions.Infrastructure
{
    public class ForceAutoEventSubscription : IMessage { }

    /// <summary>
    /// Runs at startup so that the endpoint's Service Bus subscription (installed by NServiceBus) exists
    /// before any events are published, even when no event has yet been received.
    /// </summary>
    public class ForceAutoEventSubscriptionFunction(IFunctionEndpoint functionEndpoint)
    {
        [Function("ForceAutoSubscriptionFunction")]
        public async Task Run([TimerTrigger("* * * 1 1 *", RunOnStartup = true)] TimerInfo myTimer,
            ILogger logger, FunctionContext executionContext)
        {
            var sendOptions = SendLocally.Options;
            sendOptions.SetHeader(Headers.ControlMessageHeader, bool.TrueString);
            sendOptions.SetHeader(Headers.MessageIntent, "Send");
            await functionEndpoint.Send(new ForceAutoEventSubscription(), sendOptions, executionContext);
        }
    }

    public class ForceAutoEventSubscriptionHandler : IHandleMessages<ForceAutoEventSubscription>
    {
        public Task Handle(ForceAutoEventSubscription message, IMessageHandlerContext context)
            => Task.CompletedTask;
    }
}
