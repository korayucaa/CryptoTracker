
namespace CryptoTracker.Infrastructure.Services;

public sealed class RedisCircuitBreaker
{
    private readonly object _lock = new();
    private readonly TimeSpan _cooldownPeriod;

    private DateTimeOffset? _openUntil;

    public RedisCircuitBreaker()
        : this(TimeSpan.FromSeconds(30))
    {
    }

    public RedisCircuitBreaker(TimeSpan cooldownPeriod)
    {
        if (cooldownPeriod <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(cooldownPeriod));
        }

        _cooldownPeriod = cooldownPeriod;
    }

    public bool IsOpen
    {
        get
        {
            lock (_lock)
            {
                if (_openUntil is null)
                {
                    return false;
                }

                if (DateTimeOffset.UtcNow >= _openUntil.Value)
                {
                    _openUntil = null;
                    return false;
                }

                return true;
            }
        }
    }

    public void MarkUnavailable()
    {
        lock (_lock)
        {
            _openUntil = DateTimeOffset.UtcNow.Add(_cooldownPeriod);
        }
    }

    public void MarkAvailable()
    {
        lock (_lock)
        {
            _openUntil = null;
        }
    }
}
