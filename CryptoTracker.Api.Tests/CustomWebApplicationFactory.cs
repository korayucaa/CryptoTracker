
using CryptoTracker.Api.Tests.Fakes;
using CryptoTracker.Application.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace CryptoTracker.Api.Tests;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IHostedService>();
            services.RemoveAll<ICoinMarketDataService>();
            services.RemoveAll<ICoinRepository>();

            services.AddSingleton<ICoinMarketDataService, FakeCoinMarketDataService>();
            services.AddSingleton<ICoinRepository, FakeCoinRepository>();
        });
    }
}
