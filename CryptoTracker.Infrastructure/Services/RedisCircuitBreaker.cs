
namespace CryptoTracker.Infrastructure.Services;

public enum CircuitState
{
    Closed,
    Open,
    HalfOpen
}

public class RedisCircuitBreaker
{
    private readonly object _lock = new();
    private readonly TimeSpan _cooldownPeriod;

    private CircuitState _state = CircuitState.Closed;
    private DateTimeOffset? _openUntil;
    private bool _halfOpenProbeInProgress;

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

    public CircuitState State
    {
        get
        {
            lock (_lock)
            {
                UpdateState();
                return _state;
            }
        }
    }

    public bool TryEnter(out bool isHalfOpenProbe)
    {
        lock (_lock)
        {
            UpdateState();

            isHalfOpenProbe = false;

            if (_state == CircuitState.Open)
            {
                return false;
            }

            if (_state == CircuitState.HalfOpen)
            {
                if (_halfOpenProbeInProgress)
                {
                    return false;
                }

                _halfOpenProbeInProgress = true;
                isHalfOpenProbe = true;
            }

            return true;
        }
    }

    public void MarkUnavailable()
    {
        lock (_lock)
        {
            _state = CircuitState.Open;
            _openUntil = DateTimeOffset.UtcNow.Add(_cooldownPeriod);
            _halfOpenProbeInProgress = false;
        }
    }

    public void MarkAvailable()
    {
        lock (_lock)
        {
            _state = CircuitState.Closed;
            _openUntil = null;
            _halfOpenProbeInProgress = false;
        }
    }

    public void ReleaseProbe()
    {
        lock (_lock)
        {
            if (_state == CircuitState.HalfOpen)
            {
                _halfOpenProbeInProgress = false;
            }
        }
    }

    private void UpdateState()
    {
        if (_state == CircuitState.Open &&
            _openUntil.HasValue &&
            DateTimeOffset.UtcNow >= _openUntil.Value)
        {
            _state = CircuitState.HalfOpen;
            _halfOpenProbeInProgress = false;
        }
    }
}

public sealed class RateLimitCircuitBreaker : RedisCircuitBreaker
{
    public RateLimitCircuitBreaker()
    {
    }

    public RateLimitCircuitBreaker(TimeSpan cooldownPeriod)
        : base(cooldownPeriod)
    {
    }
}
