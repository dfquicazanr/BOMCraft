using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using BOMCraft.Api.DTOs;
using Xunit;

namespace BOMCraft.Api.Tests;

internal static class TestJson
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };
}

public class AuthTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public AuthTests(CustomWebApplicationFactory factory) => _client = factory.CreateClient();

    [Fact]
    public async Task Register_Login_ReturnsJwt()
    {
        var email = $"user_{Guid.NewGuid():N}@test.com";
        var registerBody = JsonSerializer.Serialize(new
        {
            email,
            passphrase = "Password1!",
            displayName = "Test User",
            workspaceName = "Test Workspace"
        });
        var register = await _client.PostAsync("/api/auth/register",
            new StringContent(registerBody, Encoding.UTF8, "application/json"));

        if (!register.IsSuccessStatusCode)
        {
            var body = await register.Content.ReadAsStringAsync();
            Assert.Fail($"Register failed: {register.StatusCode} {body}");
        }
        var reg = await register.Content.ReadFromJsonAsync<AuthResponse>(TestJson.Options);
        Assert.NotNull(reg?.AccessToken);

        var loginBody = JsonSerializer.Serialize(new { email, passphrase = "Password1!" });
        var login = await _client.PostAsync("/api/auth/login",
            new StringContent(loginBody, Encoding.UTF8, "application/json"));
        login.EnsureSuccessStatusCode();
        var auth = await login.Content.ReadFromJsonAsync<AuthResponse>(TestJson.Options);
        Assert.NotNull(auth?.AccessToken);
        Assert.Equal("Admin", auth.Role);
    }

    [Fact]
    public async Task Login_WithWrongPassword_ReturnsUnauthorized()
    {
        var email = $"user_{Guid.NewGuid():N}@test.com";
        var regBody = JsonSerializer.Serialize(new
        {
            email,
            passphrase = "Password1!",
            displayName = "Test",
            workspaceName = "WS"
        });
        await _client.PostAsync("/api/auth/register",
            new StringContent(regBody, Encoding.UTF8, "application/json"));

        var badLogin = JsonSerializer.Serialize(new { email, passphrase = "WrongPass1!" });
        var login = await _client.PostAsync("/api/auth/login",
            new StringContent(badLogin, Encoding.UTF8, "application/json"));
        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, login.StatusCode);
    }
}
