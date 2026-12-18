using CryptoTracker.Application.Interfaces;
using CryptoTracker.Infrastructure.Services;
using CryptoTracker.Api.Exceptions;
using CryptoTracker.Application.Services;
using CryptoTracker.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using CryptoTracker.Infrastructure.Repositories;
using StackExchange.Redis;
using CryptoTracker.Api.Middleware;
var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddHttpLogging(options =>
{
    options.LoggingFields =
        Microsoft.AspNetCore.HttpLogging.HttpLoggingFields.RequestMethod |
        Microsoft.AspNetCore.HttpLogging.HttpLoggingFields.RequestPath |
        Microsoft.AspNetCore.HttpLogging.HttpLoggingFields.ResponseStatusCode |
        Microsoft.AspNetCore.HttpLogging.HttpLoggingFields.Duration;
});
builder.Services.AddMemoryCache();


var redisConnectionString =
    builder.Configuration.GetConnectionString("Redis") ?? "localhost:6379";

var redisConfiguration =
    $"{redisConnectionString},abortConnect=false,defaultDatabase=1";

builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = redisConfiguration;
    options.InstanceName = "CryptoTracker:";
});

builder.Services.AddSingleton<IConnectionMultiplexer>(
    ConnectionMultiplexer.Connect(redisConfiguration));


builder.Services.AddSingleton<IRedisLockService, RedisLockService>();
builder.Services.AddSingleton<RedisCircuitBreaker>();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddScoped<ICoinRepository, CoinRepository>();
builder.Services.AddScoped<ICoinService, CoinService>();
builder.Services.AddHostedService<CoinBackgroundService>();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddHttpClient<ICoinMarketDataService, BinanceCoinMarketDataService>(client =>
{
    client.BaseAddress = new Uri("https://data-api.binance.vision/");
});

//builder.Services.AddOpenApi();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseExceptionHandler();
app.UseHttpLogging();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

if (builder.Configuration.GetValue<bool>(
    "RateLimiting:Enabled", true))
{
    app.UseMiddleware<RedisRateLimitingMiddleware>();
}
app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program { }