using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using BOMCraft.Api.DTOs;
using static BOMCraft.Api.Tests.TestJson;

namespace BOMCraft.Api.Tests;

public class SplitDomainApiTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public SplitDomainApiTests(CustomWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task CanCreatePurchasedManufacturedAndMaterialEntities()
    {
        var client = await CreateAuthedClientAsync();

        var purchasedCreate = await client.PostAsync("/api/purchased-parts",
            new StringContent(JsonSerializer.Serialize(new
            {
                name = "Tuning Peg",
                unit = "unit",
                description = "Bought part",
                sku = "PEG-01"
            }), Encoding.UTF8, "application/json"));
        purchasedCreate.EnsureSuccessStatusCode();

        var manufacturedCreate = await client.PostAsync("/api/manufactured-parts",
            new StringContent(JsonSerializer.Serialize(new
            {
                name = "Violin Neck",
                unit = "unit",
                description = "Printed in house"
            }), Encoding.UTF8, "application/json"));
        manufacturedCreate.EnsureSuccessStatusCode();
        var manufactured = await manufacturedCreate.Content.ReadFromJsonAsync<ManufacturedPartDto>(Options);
        Assert.NotNull(manufactured);

        var materialCreate = await client.PostAsync("/api/materials",
            new StringContent(JsonSerializer.Serialize(new
            {
                name = "PLA",
                unit = "g",
                notes = "matte black"
            }), Encoding.UTF8, "application/json"));
        materialCreate.EnsureSuccessStatusCode();
        var material = await materialCreate.Content.ReadFromJsonAsync<MaterialDto>(Options);
        Assert.NotNull(material);

        var listingCreate = await client.PostAsync($"/api/materials/{material!.Id}/listings",
            new StringContent(JsonSerializer.Serialize(new
            {
                supplierName = "Vendor",
                price = 120,
                shippingCost = 0,
                currency = "USD",
                packCount = 4,
                unitsPerPack = 1000,
                isDefault = true
            }), Encoding.UTF8, "application/json"));
        listingCreate.EnsureSuccessStatusCode();

        var usageCreate = await client.PostAsync($"/api/manufactured-parts/{manufactured!.Id}/materials",
            new StringContent(JsonSerializer.Serialize(new
            {
                materialId = material.Id,
                amount = 200,
                unit = "g",
                costPolicyOverride = "ProportionalUsage"
            }), Encoding.UTF8, "application/json"));
        usageCreate.EnsureSuccessStatusCode();

        var materials = await client.GetFromJsonAsync<List<ManufacturedPartMaterialUsageDto>>($"/api/manufactured-parts/{manufactured.Id}/materials");
        Assert.NotNull(materials);
        Assert.Single(materials!);
    }

    private async Task<HttpClient> CreateAuthedClientAsync()
    {
        var client = _factory.CreateClient();
        var email = $"split_{Guid.NewGuid():N}@test.com";
        var registerBody = JsonSerializer.Serialize(new
        {
            email,
            passphrase = "Password1!",
            displayName = "Split User",
            workspaceName = "Split Workspace"
        });
        var register = await client.PostAsync("/api/auth/register", new StringContent(registerBody, Encoding.UTF8, "application/json"));
        register.EnsureSuccessStatusCode();
        var auth = await register.Content.ReadFromJsonAsync<AuthResponse>(Options);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);
        return client;
    }
}
