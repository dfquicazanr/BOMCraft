using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using BOMCraft.Api.DTOs;
using Xunit;
using static BOMCraft.Api.Tests.TestJson;

namespace BOMCraft.Api.Tests;

public class WorkspaceIsolationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public WorkspaceIsolationTests(CustomWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task PurchasedParts_AreScopedToAuthenticatedWorkspace()
    {
        var clientA = _factory.CreateClient();
        var emailA = $"a_{Guid.NewGuid():N}@test.com";
        var regABody = JsonSerializer.Serialize(new
        {
            email = emailA,
            passphrase = "Password1!",
            displayName = "User A",
            workspaceName = "Workspace A"
        });
        var regA = await clientA.PostAsync("/api/auth/register",
            new StringContent(regABody, Encoding.UTF8, "application/json"));
        regA.EnsureSuccessStatusCode();
        var authA = await regA.Content.ReadFromJsonAsync<AuthResponse>(Options);
        Assert.False(string.IsNullOrEmpty(authA?.AccessToken));

        clientA.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", authA!.AccessToken);

        var createBody = JsonSerializer.Serialize(new { name = "Secret Part A", unit = "unit" });
        var create = await clientA.PostAsync("/api/purchased-parts",
            new StringContent(createBody, Encoding.UTF8, "application/json"));
        Assert.Equal(System.Net.HttpStatusCode.OK, create.StatusCode);

        var clientB = _factory.CreateClient();
        var emailB = $"b_{Guid.NewGuid():N}@test.com";
        var regBBody = JsonSerializer.Serialize(new
        {
            email = emailB,
            passphrase = "Password1!",
            displayName = "User B",
            workspaceName = "Workspace B"
        });
        var regB = await clientB.PostAsync("/api/auth/register",
            new StringContent(regBBody, Encoding.UTF8, "application/json"));
        regB.EnsureSuccessStatusCode();
        var authB = await regB.Content.ReadFromJsonAsync<AuthResponse>(Options);

        clientB.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", authB!.AccessToken);

        var listB = await clientB.GetFromJsonAsync<List<PurchasedPartDto>>("/api/purchased-parts");
        Assert.DoesNotContain(listB!, c => c.Name == "Secret Part A");
    }
}
