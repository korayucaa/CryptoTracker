
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;

namespace CryptoTracker.Api.Tests;

public class RedisRateLimitingWebApplicationFactory
    : CustomWebApplicationFactory
{
    protected override void ConfigureWebHost(
        IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);

        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ConnectionStrings:Redis"] =
                        "localhost:6379,defaultDatabase=1",

                    ["RateLimiting:Enabled"] = "true"
                });
        });
    }
}
