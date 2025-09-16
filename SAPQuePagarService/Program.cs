using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SAPQuePagarDataAccess;
using SAPQuePagarService.Services;

namespace SAPQuePagarService
{
    public class Program
    {
        public static void Main(string[] args)
        {
            CreateHostBuilder(args).Build().Run();
        }

        public static IHostBuilder CreateHostBuilder(string[] args) =>
            Host.CreateDefaultBuilder(args)
                .UseWindowsService(options =>
                {
                    options.ServiceName = "SAPQuePagarIntegration";
                })
                .ConfigureServices((hostContext, services) =>
                {
                    // Add logging
                    services.AddLogging(builder =>
                    {
                        builder.AddConsole();
                        builder.AddEventLog();
                    });

                    // Add configuration
                    services.AddSingleton<IConfiguration>(hostContext.Configuration);

                    // Add SAP connection manager
                    services.AddSingleton<SAPConnectionManager>();

                    // Add repositories
                    services.AddScoped<SAPDocumentRepository>();
                    services.AddScoped<DocumentTransformer>();

                    // Add services
                    services.AddScoped<QuePagarApiService>();
                    services.AddScoped<IntegrationService>();

                    // Add the main worker service
                    services.AddHostedService<QuePagarSyncWorker>();
                });
    }
}
