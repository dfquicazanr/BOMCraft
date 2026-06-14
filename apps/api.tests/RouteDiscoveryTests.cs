using Microsoft.AspNetCore.Routing;

using Microsoft.Extensions.DependencyInjection;

using Xunit;



namespace BOMCraft.Api.Tests;



public class RouteDiscoveryTests : IClassFixture<CustomWebApplicationFactory>

{

    private readonly CustomWebApplicationFactory _factory;



    public RouteDiscoveryTests(CustomWebApplicationFactory factory) => _factory = factory;



    [Fact]

    public void Endpoints_IncludePurchasedPartsPost()

    {

        using var scope = _factory.Services.CreateScope();

        var endpoints = scope.ServiceProvider.GetRequiredService<EndpointDataSource>();

        var routes = endpoints.Endpoints

            .OfType<RouteEndpoint>()

            .Select(e => $"{string.Join(",", e.Metadata.OfType<HttpMethodMetadata>().SelectMany(m => m.HttpMethods))} {e.RoutePattern.RawText}")

            .Where(r => r.Contains("purchased-part", StringComparison.OrdinalIgnoreCase))

            .ToList();



        Assert.Contains(routes, r => r.Contains("POST", StringComparison.OrdinalIgnoreCase));

        Assert.NotEmpty(routes);

        Assert.Contains(routes, r => r.Contains("api/purchased-parts", StringComparison.OrdinalIgnoreCase));

    }



    [Fact]

    public async Task GetPurchasedParts_WithoutAuth_Returns401()

    {

        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/purchased-parts");

        Assert.True(

            response.StatusCode is System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden,

            $"Expected 401/403, got {response.StatusCode}");

    }

}

