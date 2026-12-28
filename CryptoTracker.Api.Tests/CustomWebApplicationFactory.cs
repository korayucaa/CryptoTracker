
using CryptoTracker.Api.Tests.Fakes;
using CryptoTracker.Application.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Configuration;

namespace CryptoTracker.Api.Tests;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IHostedService>();
            services.RemoveAll<ICoinMarketDataService>();
            services.RemoveAll<ICoinRepository>();

            services.AddSingleton<ICoinMarketDataService, FakeCoinMarketDataService>();
            services.AddSingleton<ICoinRepository, FakeCoinRepository>();
        });
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ConnectionStrings:Redis"] =
                        "localhost:6379,defaultDatabase=2",

                    ["RateLimiting:Enabled"] = "false",

                    ["Jwt:Key"] =
                        "TEST-ONLY-CHANGE-ME-32CHARS-MINIMUM-KEY!",

                    ["Jwt:Issuer"] = "CryptoTracker",

                    ["Jwt:Audience"] = "CryptoTrackerClient"
                });
        });
    }
}
