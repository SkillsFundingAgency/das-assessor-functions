using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using NServiceBus;
using SFA.DAS.Assessor.Functions.Infrastructure;
using System.Net;

namespace SFA.DAS.Assessor.Functions.Extensions
{
    public static class ConfigureNServiceBusExtension
    {
        public const string EndpointName = "SFA.DAS.Assessor.Functions";

        public static IHostBuilder ConfigureNServiceBus(this IHostBuilder hostBuilder, IConfiguration configuration)
        {
            var serviceBusConnectionString = configuration["AzureWebJobsServiceBus"];
            if (string.IsNullOrEmpty(serviceBusConnectionString)
                || string.Equals(serviceBusConnectionString, "Disabled", StringComparison.OrdinalIgnoreCase))
            {
                // skip configuring NServiceBus
                return hostBuilder;
            }

            hostBuilder.UseNServiceBus((configuration, endpointConfiguration) =>
            {
                endpointConfiguration.Transport.SubscriptionRuleNamingConvention = AzureQueueNameShortener.Shorten;

                endpointConfiguration.AdvancedConfiguration.EnableInstallers();

                endpointConfiguration.AdvancedConfiguration.SendFailedMessagesTo($"{EndpointName}-error");

                endpointConfiguration.AdvancedConfiguration
                    .Recoverability()
                    .CustomPolicy(EmployerPrintRecoverabilityPolicy.Decide);

                endpointConfiguration.AdvancedConfiguration.Conventions()
                    .DefiningMessagesAs(IsMessage)
                    .DefiningEventsAs(IsEvent)
                    .DefiningCommandsAs(IsCommand);

                var persistence = endpointConfiguration.AdvancedConfiguration.UsePersistence<AzureTablePersistence>();
                persistence.ConnectionString(configuration["AzureWebJobsStorage"]);

                var decodedLicence = WebUtility.HtmlDecode(configuration["NServiceBusConfiguration:License"]);
                endpointConfiguration.AdvancedConfiguration.License(decodedLicence);
            });

            return hostBuilder;
        }

        private static bool IsMessage(Type t) => typeof(IMessage).IsAssignableFrom(t) || IsSfaMessage(t, "Messages");

        private static bool IsEvent(Type t) => typeof(IEvent).IsAssignableFrom(t) || IsSfaMessage(t, "Messages.Events");

        private static bool IsCommand(Type t) => typeof(ICommand).IsAssignableFrom(t) || IsSfaMessage(t, "Messages.Commands");

        private static bool IsSfaMessage(Type t, string namespaceSuffix)
            => t.Namespace != null &&
               t.Namespace.StartsWith("SFA.DAS") &&
               t.Namespace.EndsWith(namespaceSuffix);
    }
}
