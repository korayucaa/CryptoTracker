
using System.Net;
using CryptoTracker.Api.Tests.Fakes;
using CryptoTracker.Application.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Text.Json;
namespace CryptoTracker.Api.Tests;

public class CoinsControllerTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;
    private readonly FakeCoinMarketDataService _fakeMarketDataService;


    public CoinsControllerTests(WebApplicationFactory<Program> factory)
    {
        _fakeMarketDataService = new FakeCoinMarketDataService();

        var fakeCoinRepository = new FakeCoinRepository();

        var customFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<ICoinMarketDataService>();
                services.RemoveAll<ICoinRepository>();

                services.AddSingleton<ICoinMarketDataService>(
                    _fakeMarketDataService);

                services.AddSingleton<ICoinRepository>(
                    fakeCoinRepository);
            });
        });

        _client = customFactory.CreateClient();
    }


    [Fact]
    public async Task GetCoins_WithInvalidSortBy_ReturnsBadRequest()
    {
        var response = await _client.GetAsync("/api/Coins?sortBy=invalid");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetCoins_WithPriceChangeSort_ReturnsOk()
    {
        var response = await _client.GetAsync("/api/Coins?sortBy=priceChange");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetCoins_WithVolumeSort_ReturnsOk()
    {
        var response = await _client.GetAsync("/api/Coins?sortBy=volume");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetCoins_WithPriceChangeSort_ReturnsCoinsInDescendingOrder()
    {
        // Arrange & Act
        var response = await _client.GetAsync(
            "/api/Coins?sortBy=priceChange&descending=true&pageSize=10");

        var content = await response.Content.ReadAsStringAsync();

        using var jsonDocument = JsonDocument.Parse(content);

        var items = jsonDocument.RootElement
            .GetProperty("data")
            .GetProperty("items");

        var symbols = items
            .EnumerateArray()
            .Select(item => item.GetProperty("symbol").GetString())
            .ToList();

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        Assert.Equal(
            new[] { "BNBUSDT", "BTCUSDT", "ETHUSDT" },
            symbols);
    }


    [Fact]
    public async Task GetCoins_WithVolumeSort_ReturnsCoinsInDescendingOrder()
    {
        // Arrange & Act
        var response = await _client.GetAsync(
            "/api/Coins?sortBy=volume&descending=true&pageSize=10");

        var content = await response.Content.ReadAsStringAsync();

        using var jsonDocument = JsonDocument.Parse(content);

        var items = jsonDocument.RootElement
            .GetProperty("data")
            .GetProperty("items");

        var symbols = items
            .EnumerateArray()
            .Select(item => item.GetProperty("symbol").GetString())
            .ToList();

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        Assert.Equal(
            new[] { "BTCUSDT", "ETHUSDT", "BNBUSDT" },
            symbols);
    }

    [Fact]
    public async Task GetCoins_WithPageSizeTwo_ReturnsCorrectPagination()
    {
        // Arrange & Act
        var response = await _client.GetAsync(
            "/api/Coins?page=1&pageSize=2");

        var content = await response.Content.ReadAsStringAsync();

        using var jsonDocument = JsonDocument.Parse(content);

        var data = jsonDocument.RootElement.GetProperty("data");

        var items = data.GetProperty("items");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        Assert.Equal(2, items.GetArrayLength());
        Assert.Equal(1, data.GetProperty("page").GetInt32());
        Assert.Equal(2, data.GetProperty("pageSize").GetInt32());
        Assert.Equal(3, data.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, data.GetProperty("totalPages").GetInt32());
    }

    [Fact]
    public async Task GetCoins_WithSecondPage_ReturnsRemainingCoin()
    {
        // Arrange & Act
        var response = await _client.GetAsync(
            "/api/Coins?page=2&pageSize=2");

        var content = await response.Content.ReadAsStringAsync();

        using var jsonDocument = JsonDocument.Parse(content);

        var data = jsonDocument.RootElement.GetProperty("data");

        var items = data.GetProperty("items");

        var symbols = items
            .EnumerateArray()
            .Select(item => item.GetProperty("symbol").GetString())
            .ToList();

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        Assert.Single(symbols);
        Assert.Equal("BNBUSDT", symbols[0]);
        Assert.Equal(2, data.GetProperty("page").GetInt32());
    }

    [Fact]
    public async Task GetCoins_WithSymbolFilter_ReturnsMatchingCoins()
    {
        // Arrange & Act
        var response = await _client.GetAsync(
            "/api/Coins?symbol=BTC");

        var content = await response.Content.ReadAsStringAsync();

        using var jsonDocument = JsonDocument.Parse(content);

        var items = jsonDocument.RootElement
            .GetProperty("data")
            .GetProperty("items");

        var symbols = items
            .EnumerateArray()
            .Select(item => item.GetProperty("symbol").GetString())
            .ToList();

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        Assert.Single(symbols);
        Assert.Equal("BTCUSDT", symbols[0]);
    }

    [Fact]
    public async Task GetCoins_WithLowercaseSymbolFilter_ReturnsMatchingCoins()
    {
        // Arrange & Act
        var response = await _client.GetAsync(
            "/api/Coins?symbol=btc");

        var content = await response.Content.ReadAsStringAsync();

        using var jsonDocument = JsonDocument.Parse(content);

        var items = jsonDocument.RootElement
            .GetProperty("data")
            .GetProperty("items");

        var symbols = items
            .EnumerateArray()
            .Select(item => item.GetProperty("symbol").GetString())
            .ToList();

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        Assert.Single(symbols);
        Assert.Equal("BTCUSDT", symbols[0]);
    }

    [Fact]
    public async Task GetCoins_WithUnknownSymbol_ReturnsEmptyList()
    {
        // Arrange & Act
        var response = await _client.GetAsync(
            "/api/Coins?symbol=XYZ");

        var content = await response.Content.ReadAsStringAsync();

        using var jsonDocument = JsonDocument.Parse(content);

        var data = jsonDocument.RootElement.GetProperty("data");

        var items = data.GetProperty("items");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        Assert.Empty(items.EnumerateArray());

        Assert.Equal(0, data.GetProperty("totalCount").GetInt32());
        Assert.Equal(0, data.GetProperty("totalPages").GetInt32());
    }
    [Fact]
    public async Task GetCoins_WithPageSizeAboveLimit_LimitsPageSizeTo100()
    {
        var response = await _client.GetAsync(
            "/api/Coins?pageSize=500");

        var content = await response.Content.ReadAsStringAsync();

        using var jsonDocument = JsonDocument.Parse(content);

        var data = jsonDocument.RootElement.GetProperty("data");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(100, data.GetProperty("pageSize").GetInt32());
    }
    [Fact]
    public async Task GetCoins_WithPageSizeBelowLimit_LimitsPageSizeToOne()
    {
        var response = await _client.GetAsync(
            "/api/Coins?pageSize=0");

        var content = await response.Content.ReadAsStringAsync();

        using var jsonDocument = JsonDocument.Parse(content);

        var data = jsonDocument.RootElement.GetProperty("data");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, data.GetProperty("pageSize").GetInt32());
    }

    [Fact]
    public async Task GetCoins_WithAscendingPriceChangeSort_ReturnsCoinsInAscendingOrder()
    {
        var response = await _client.GetAsync(
            "/api/Coins?sortBy=priceChange&descending=false&pageSize=10");

        var content = await response.Content.ReadAsStringAsync();

        using var jsonDocument = JsonDocument.Parse(content);

        var items = jsonDocument.RootElement
            .GetProperty("data")
            .GetProperty("items");

        var symbols = items
            .EnumerateArray()
            .Select(item => item.GetProperty("symbol").GetString())
            .ToList();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        Assert.Equal(
            new[] { "ETHUSDT", "BTCUSDT", "BNBUSDT" },
            symbols);
    }

    [Fact]
    public async Task GetCoins_WithSymbolFilterAndPriceChangeSort_ReturnsFilteredAndSortedCoins()
    {
        var response = await _client.GetAsync(
            "/api/Coins?symbol=USDT&sortBy=priceChange&descending=true");

        var content = await response.Content.ReadAsStringAsync();

        using var jsonDocument = JsonDocument.Parse(content);

        var items = jsonDocument.RootElement
            .GetProperty("data")
            .GetProperty("items");

        var symbols = items
            .EnumerateArray()
            .Select(item => item.GetProperty("symbol").GetString())
            .ToList();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        Assert.Equal(
            new[] { "BNBUSDT", "BTCUSDT", "ETHUSDT" },
            symbols);
    }

    [Fact]
    public async Task GetCoins_ReturnsSuccessfulApiResponse()
    {
        var response = await _client.GetAsync("/api/Coins");

        var content = await response.Content.ReadAsStringAsync();

        using var jsonDocument = JsonDocument.Parse(content);

        var root = jsonDocument.RootElement;

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(root.GetProperty("success").GetBoolean());

        Assert.Equal(
            "Coin listesi başarıyla getirildi.",
            root.GetProperty("message").GetString());

        Assert.True(root.TryGetProperty("data", out _));
    }

    [Fact]
    public async Task GetCoins_WhenBinanceFails_ReturnsCoinsFromRepository()
    {
        // Arrange
        _fakeMarketDataService.ShouldThrowException = true;

        // Act
        var response = await _client.GetAsync("/api/Coins");

        var content = await response.Content.ReadAsStringAsync();

        using var jsonDocument = JsonDocument.Parse(content);

        var items = jsonDocument.RootElement
            .GetProperty("data")
            .GetProperty("items");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        Assert.Single(items.EnumerateArray());

        Assert.Equal(
            "BTCUSDT",
            items[0].GetProperty("symbol").GetString());

        Assert.Equal(
            90000,
            items[0].GetProperty("currentPrice").GetDecimal());
    }

}
