namespace ApexPost.Tests;

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ApexPost.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

/// <summary>Integration coverage for the endpoints used by the Week7 Blazor client.</summary>
public sealed class BlazorApiIntegrationTests : IClassFixture<ApiWebApplicationFactory>
{
    private readonly ApiWebApplicationFactory _factory;

    public BlazorApiIntegrationTests(ApiWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private async Task SeedAsync()
    {
        await _factory.EnsureDatabaseReadyAsync();
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApexPostDbContext>();
        await SeedDataBootstrap.InitializeAsync(db);
    }

    [Fact]
    public async Task HealthEndpoint_AllowsBlazorOrigin()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("Origin", "http://localhost:5225");

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("http://localhost:5225", response.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("no-referrer", response.Headers.GetValues("Referrer-Policy").Single());
        Assert.Contains("default-src 'none'", response.Headers.GetValues("Content-Security-Policy").Single());
    }

    [Fact]
    public async Task Login_WithSeededStaff_ReturnsBearerToken_AndAuthorizesProducts()
    {
        await SeedAsync();
        var client = _factory.CreateClient();

        var invalid = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "ella.north@apexpost.local",
            password = "wrong-password"
        });
        Assert.Equal(HttpStatusCode.Unauthorized, invalid.StatusCode);

        var login = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "ella.north@apexpost.local",
            password = "ApexPostAdmin123!"
        });

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var body = await login.Content.ReadFromJsonAsync<JsonElement>();
        var token = body.GetProperty("accessToken").GetString();
        Assert.False(string.IsNullOrWhiteSpace(token));
        Assert.Equal("Bearer", body.GetProperty("tokenType").GetString());

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var products = await client.GetAsync("/api/products");

        Assert.Equal(HttpStatusCode.OK, products.StatusCode);
        var productsBody = await products.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(JsonValueKind.Array, productsBody.ValueKind);
        Assert.True(productsBody.GetArrayLength() > 0);
    }

    [Fact]
    public async Task Products_Write_RequiresAdminRole()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", await _factory.GetTokenAsync("Courier"));

        var response = await client.PostAsJsonAsync("/api/products", new
        {
            sku = "SKU-FORBIDDEN",
            name = "Forbidden Product",
            category = "Packaging",
            price = 1.00m,
            taxCategory = "Standard"
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Products_Crud_WorksWithBearerToken()
    {
        await _factory.EnsureDatabaseReadyAsync();
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", await _factory.GetTokenAsync("Admin"));

        var create = await client.PostAsJsonAsync("/api/products", new
        {
            sku = "SKU-BLAZOR-001",
            name = "Blazor Test Product",
            category = "Packaging",
            price = 12.34m,
            taxCategory = "Standard"
        });

        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var created = await create.Content.ReadFromJsonAsync<JsonElement>();
        var id = created.GetProperty("id").GetGuid();
        Assert.Equal("SKU-BLAZOR-001", created.GetProperty("sku").GetString());

        var update = await client.PutAsJsonAsync($"/api/products/{id}", new
        {
            sku = "SKU-BLAZOR-001",
            name = "Blazor Test Product Updated",
            category = "Stationery",
            price = 15.50m,
            taxCategory = "Reduced"
        });

        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var updated = await update.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Blazor Test Product Updated", updated.GetProperty("name").GetString());
        Assert.Equal("Stationery", updated.GetProperty("category").GetString());

        var delete = await client.DeleteAsync($"/api/products/{id}");
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

        var get = await client.GetAsync($"/api/products/{id}");
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
    }
}
