using System.Net;

namespace CryptoTracker.Api.Tests;

public class UsersControllerTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public UsersControllerTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetCurrentUser_WithoutToken_ReturnsUnauthorized()
    {
        var response = await _client.GetAsync("/api/Users/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AdminOnly_WithoutToken_ReturnsUnauthorized()
    {
        var response = await _client.GetAsync("/api/Users/admin");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
