
using CryptoTracker.Domain.Entities;

namespace CryptoTracker.Application.Models;

public class CoinQueryResult
{
    public IReadOnlyList<Coin> Items { get; set; } = [];

    public int TotalCount { get; set; }
}
