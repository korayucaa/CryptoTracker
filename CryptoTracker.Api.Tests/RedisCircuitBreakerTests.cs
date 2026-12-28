
using CryptoTracker.Infrastructure.Services;

namespace CryptoTracker.Api.Tests;

public class RedisCircuitBreakerTests
{
    [Fact]
    public void TryEnter_WhenClosed_AllowsRequest()
    {
        var breaker = new RedisCircuitBreaker();

        var result = breaker.TryEnter(out var isHalfOpenProbe);

        Assert.True(result);
        Assert.False(isHalfOpenProbe);
        Assert.Equal(CircuitState.Closed, breaker.State);
    }

    [Fact]
    public void TryEnter_WhenOpen_RejectsRequest()
    {
        var breaker = new RedisCircuitBreaker();

        breaker.MarkUnavailable();

        var result = breaker.TryEnter(out var isHalfOpenProbe);

        Assert.False(result);
        Assert.False(isHalfOpenProbe);
        Assert.Equal(CircuitState.Open, breaker.State);
    }

    [Fact]
    public async Task TryEnter_AfterCooldown_AllowsOnlyOneHalfOpenProbe()
    {
        var breaker = new RedisCircuitBreaker(
            TimeSpan.FromMilliseconds(100));

        breaker.MarkUnavailable();

        await Task.Delay(200);

        Assert.Equal(CircuitState.HalfOpen, breaker.State);

        var firstResult = breaker.TryEnter(out var firstProbe);
        var secondResult = breaker.TryEnter(out var secondProbe);

        Assert.True(firstResult);
        Assert.True(firstProbe);

        Assert.False(secondResult);
        Assert.False(secondProbe);
    }

    [Fact]
    public async Task MarkAvailable_WhenHalfOpen_ClosesCircuit()
    {
        var breaker = new RedisCircuitBreaker(
            TimeSpan.FromMilliseconds(100));

        breaker.MarkUnavailable();

        await Task.Delay(200);

        Assert.True(breaker.TryEnter(out var isHalfOpenProbe));
        Assert.True(isHalfOpenProbe);

        breaker.MarkAvailable();

        Assert.Equal(CircuitState.Closed, breaker.State);
        Assert.True(breaker.TryEnter(out var nextProbe));
        Assert.False(nextProbe);
    }

    [Fact]
    public async Task MarkUnavailable_WhenHalfOpen_ReopensCircuit()
    {
        var breaker = new RedisCircuitBreaker(
            TimeSpan.FromMilliseconds(100));

        breaker.MarkUnavailable();

        await Task.Delay(200);

        Assert.True(breaker.TryEnter(out _));

        breaker.MarkUnavailable();

        Assert.Equal(CircuitState.Open, breaker.State);
        Assert.False(breaker.TryEnter(out _));
    }

    [Fact]
    public async Task ReleaseProbe_WhenHalfOpen_AllowsAnotherProbe()
    {
        var breaker = new RedisCircuitBreaker(
            TimeSpan.FromMilliseconds(100));

        breaker.MarkUnavailable();

        await Task.Delay(200);

        Assert.True(breaker.TryEnter(out var firstProbe));
        Assert.True(firstProbe);

        breaker.ReleaseProbe();

        Assert.True(breaker.TryEnter(out var secondProbe));
        Assert.True(secondProbe);
    }

    [Fact]
    public void RateLimitCircuitBreaker_IsIndependentFromCacheBreaker()
    {
        var cacheBreaker = new RedisCircuitBreaker();
        var rateLimitBreaker = new RateLimitCircuitBreaker();

        cacheBreaker.MarkUnavailable();

        Assert.Equal(CircuitState.Open, cacheBreaker.State);
        Assert.Equal(CircuitState.Closed, rateLimitBreaker.State);
        Assert.True(rateLimitBreaker.TryEnter(out _));
    }
}
