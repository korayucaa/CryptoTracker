using CryptoTracker.Infrastructure.Services;
using StackExchange.Redis;

namespace CryptoTracker.Api.Middleware;

public class RedisRateLimitingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RedisRateLimitingMiddleware> _logger;

    private const int RequestLimit = 60;
    private const int WindowSeconds = 60;

    private const string RateLimitScript = """
        local count = redis.call('INCR', KEYS[1])

        if count == 1 then
            redis.call('EXPIRE', KEYS[1], ARGV[1])
        end

        local ttl = redis.call('TTL', KEYS[1])

        return { count, ttl }
        """;

    public RedisRateLimitingMiddleware(
        RequestDelegate next,
        ILogger<RedisRateLimitingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(
        HttpContext context,
        IConnectionMultiplexer redis,
        RedisCircuitBreaker circuitBreaker)
    {
        // Swagger gibi API dışındaki yolları sınırlama.
        if (!context.Request.Path.StartsWithSegments("/api"))
        {
            await _next(context);
            return;
        }

        var ipAddress = context.Connection.RemoteIpAddress?
            .MapToIPv4()
            .ToString() ?? "unknown";

        // Circuit Breaker Redis isteğine izin vermiyor.
        if (!circuitBreaker.TryEnter(out var isHalfOpenProbe))
        {
            await ReturnServiceUnavailable(context);
            return;
        }

        try
        {
            var database = redis.GetDatabase();
            var key = $"CryptoTracker:rate-limit:{ipAddress}";

            var scriptResult = await database.ScriptEvaluateAsync(
                RateLimitScript,
                new RedisKey[] { key },
                new RedisValue[] { WindowSeconds });

            RedisResult[]? result = (RedisResult[]?)scriptResult;

            if (result is null || result.Length < 2)
            {
                throw new InvalidOperationException(
                    "Redis Rate Limiting beklenmeyen bir sonuç döndürdü.");
            }

            var requestCount = (long)result[0];
            var remainingSeconds = (long)result[1];

            if (isHalfOpenProbe)
            {
                circuitBreaker.MarkAvailable();

                _logger.LogInformation(
                    "Rate Limiting Redis bağlantısı başarılı. Circuit Breaker kapatıldı.");
            }

            context.Response.Headers["X-RateLimit-Limit"] =
                RequestLimit.ToString();

            context.Response.Headers["X-RateLimit-Remaining"] =
                Math.Max(0, RequestLimit - requestCount).ToString();

            if (requestCount > RequestLimit)
            {
                context.Response.StatusCode =
                    StatusCodes.Status429TooManyRequests;

                context.Response.Headers["Retry-After"] =
                    Math.Max(1, remainingSeconds).ToString();

                _logger.LogWarning(
                    "Rate limit aşıldı. IP: {IpAddress}, İstek sayısı: {RequestCount}",
                    ipAddress,
                    requestCount);

                await context.Response.WriteAsJsonAsync(new
                {
                    success = false,
                    message = "Çok fazla istek gönderdiniz. Lütfen daha sonra tekrar deneyin."
                });

                return;
            }
        }
        catch (RedisException ex)
        {
            circuitBreaker.MarkUnavailable();

            _logger.LogError(
                ex,
                "Rate Limiting için Redis kullanılamıyor. Circuit Breaker açıldı.");

            await ReturnServiceUnavailable(context);
            return;
        }
        finally
        {
            if (isHalfOpenProbe)
            {
                circuitBreaker.ReleaseProbe();
            }
        }

        await _next(context);
    }

    private static async Task ReturnServiceUnavailable(
        HttpContext context)
    {
        context.Response.StatusCode =
            StatusCodes.Status503ServiceUnavailable;

        await context.Response.WriteAsJsonAsync(new
        {
            success = false,
            message = "İstek sınırlama servisi şu anda kullanılamıyor."
        });
    }
}
