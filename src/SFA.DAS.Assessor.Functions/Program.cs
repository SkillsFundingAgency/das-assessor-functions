using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NServiceBus;
using SFA.DAS.Assessor.Functions.Extensions;
using SFA.DAS.RequestApprenticeTraining.Functions.Extensions;

[assembly: NServiceBusTriggerFunction(ConfigureNServiceBusExtension.EndpointName)]

namespace SFA.DAS.Assessor.Functions
{
    static class Program
    {
        static async Task Main(string[] args)
        {
            var configBuilder = new ConfigurationBuilder();
            configBuilder.AddConfiguration();
            var configuration = configBuilder.Build();

            var host = new HostBuilder()
                .ConfigureFunctionsWebApplication()
                .ConfigureAppConfiguration(builder => builder.AddConfiguration(configuration))
                .ConfigureNServiceBus(configuration)
                .ConfigureServices((context, services) =>
                {
                    services.AddOpenTelemetryRegistration(context.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"]!);
                    services.AddAllServices(context.Configuration);
                })
                .ConfigureLogging((hostingContext, logging) =>
                {
                    logging.SetMinimumLevel(LogLevel.Information);

                    logging.AddFilter("Microsoft", LogLevel.Warning);
                    logging.AddFilter("System", LogLevel.Warning);
                    logging.AddFilter("SFA.DAS.Assessor.Functions", LogLevel.Information);
                })

                .Build();

            await host.RunAsync();
        }
    }
}
