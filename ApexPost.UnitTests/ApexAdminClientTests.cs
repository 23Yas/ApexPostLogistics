namespace ApexPost.Tests;

using System.Net;
using System.Text;
using ApexPost.ApiClient;

/// <summary>
/// Unit tests for the admin-facing members of <see cref="ApexApiClient"/>:
/// staff login, paged shipment search, shipment update/delete, scan history
/// and product CRUD - plus <see cref="ApiErrorText"/> ProblemDetails mapping.
/// All tests use a scripted fake handler; no network I/O.
/// </summary>
public sealed class ApexAdminClientTests
{
    private static ApexApiClient ClientWith(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder)
    {
        var handler = new FakeHandler(responder);
        return new ApexApiClient(new HttpClient(handler) { BaseAddress = new Uri("https://api.test/") });
    }

    private static HttpResponseMessage Json(HttpStatusCode status, string body) => new(status)
    {
        Content = new StringContent(body, Encoding.UTF8, "application/json")
    };

    private static HttpResponseMessage Problem(HttpStatusCode status, string detail) => new(status)
    {
        Content = new StringContent(
            $$"""{"title":"Error","status":{{(int)status}},"detail":"{{detail}}"}""",
            Encoding.UTF8, "application/problem+json")
    };

    // ---------- Login ----------

    [Fact]
    public async Task LoginAsync_200_ReturnsToken()
    {
        var client = ClientWith((_, _) => Task.FromResult(Json(HttpStatusCode.OK,
            """{"accessToken":"abc.def.ghi","tokenType":"Bearer"}""")));

        var result = await client.LoginAsync(new LoginRequestDto { Email = "a@b.c", Password = "pw" });

        Assert.Equal("abc.def.ghi", result.AccessToken);
        Assert.Equal("Bearer", result.TokenType);
    }

    [Fact]
    public async Task LoginAsync_401_ThrowsWithProblemDetail()
    {
        var client = ClientWith((_, _) => Task.FromResult(Problem(HttpStatusCode.Unauthorized, "Invalid email or password")));

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() =>
            client.LoginAsync(new LoginRequestDto { Email = "a@b.c", Password = "bad" }));

        Assert.Equal(HttpStatusCode.Unauthorized, ex.StatusCode);
        Assert.Contains("Invalid email or password", ex.Message);
    }

    // ---------- Shipment search ----------

    [Fact]
    public async Task SearchShipmentsAsync_BuildsQueryString()
    {
        string? capturedUrl = null;
        var client = ClientWith((request, _) =>
        {
            capturedUrl = request.RequestUri!.GetComponents(UriComponents.Query, UriFormat.UriEscaped);
            return Task.FromResult(Json(HttpStatusCode.OK, "[]"));
        });

        await client.SearchShipmentsAsync(page: 2, pageSize: 10, status: "In Transit", city: "Birmingham");

        Assert.Contains("page=2", capturedUrl);
        Assert.Contains("pageSize=10", capturedUrl);
        Assert.Contains("status=In%20Transit", capturedUrl);
        Assert.Contains("city=Birmingham", capturedUrl);
    }

    [Fact]
    public async Task SearchShipmentsAsync_OmitsEmptyFilters()
    {
        string? capturedUrl = null;
        var client = ClientWith((request, _) =>
        {
            capturedUrl = request.RequestUri!.GetComponents(UriComponents.Query, UriFormat.UriEscaped);
            return Task.FromResult(Json(HttpStatusCode.OK, "[]"));
        });

        await client.SearchShipmentsAsync(page: 1, pageSize: 20);

        Assert.DoesNotContain("status=", capturedUrl);
        Assert.DoesNotContain("city=", capturedUrl);
    }

    [Fact]
    public async Task SearchShipmentsAsync_200_DeserializesList()
    {
        var client = ClientWith((_, _) => Task.FromResult(Json(HttpStatusCode.OK,
            """[{"id":"11111111-1111-1111-1111-111111111111","trackingNumber":"APX-12345678","weightKg":2.5,"price":19.99,"status":"InTransit","recipient":{"name":"Sam","phone":"+441","address":"1 High St","city":"Leeds"},"latestScan":{"scanType":"InTransit","location":"Leeds Hub","scannedAtUtc":"2026-01-01T10:00:00Z"},"createdAtUtc":"2026-01-01T09:00:00Z"}]""")));

        var result = await client.SearchShipmentsAsync();

        var shipment = Assert.Single(result);
        Assert.Equal("APX-12345678", shipment.TrackingNumber);
        Assert.Equal("Leeds", shipment.Recipient!.City);
        Assert.Equal("InTransit", shipment.LatestScan!.ScanType);
    }

    [Fact]
    public async Task SearchShipmentsAsync_401_RaisesUnauthorizedEvent()
    {
        var raised = false;
        var client = ClientWith((_, _) => Task.FromResult(Problem(HttpStatusCode.Unauthorized, "expired")));
        client.Unauthorized += () => { raised = true; return Task.CompletedTask; };

        await Assert.ThrowsAsync<HttpRequestException>(() => client.SearchShipmentsAsync());

        Assert.True(raised);
    }

    // ---------- Shipment update / delete / scans ----------

    [Fact]
    public async Task UpdateShipmentAsync_200_ReturnsUpdated()
    {
        var client = ClientWith((request, _) =>
        {
            Assert.Equal("PUT", request.Method.Method);
            Assert.EndsWith("api/v2/shipments/APX-12345678", request.RequestUri!.ToString());
            return Task.FromResult(Json(HttpStatusCode.OK,
                """{"id":"11111111-1111-1111-1111-111111111111","trackingNumber":"APX-12345678","weightKg":3,"price":25,"status":"Created","recipient":{"name":"New Name","phone":"+442","address":"2 Low St","city":"York"},"latestScan":null,"createdAtUtc":"2026-01-01T09:00:00Z"}"""));
        });

        var result = await client.UpdateShipmentAsync("APX-12345678", new UpdateShipmentRequest
        {
            TrackingNumber = "APX-12345678",
            WeightKg = 3,
            Price = 25,
            RecipientName = "New Name",
            RecipientPhone = "+442",
            RecipientAddress = "2 Low St",
            RecipientCity = "York"
        });

        Assert.Equal("New Name", result.Recipient!.Name);
    }

    [Fact]
    public async Task UpdateShipmentAsync_403_ThrowsForbidden()
    {
        var client = ClientWith((_, _) => Task.FromResult(Problem(HttpStatusCode.Forbidden, "Admin role required")));

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() =>
            client.UpdateShipmentAsync("APX-12345678", new UpdateShipmentRequest { TrackingNumber = "APX-12345678" }));

        Assert.Equal(HttpStatusCode.Forbidden, ex.StatusCode);
    }

    [Fact]
    public async Task DeleteShipmentAsync_409_ThrowsConflictWithDetail()
    {
        var client = ClientWith((_, _) => Task.FromResult(Problem(HttpStatusCode.Conflict, "Only shipments in 'Created' status can be deleted")));

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => client.DeleteShipmentAsync("APX-12345678"));

        Assert.Equal(HttpStatusCode.Conflict, ex.StatusCode);
        Assert.Contains("Created", ex.Message);
    }

    [Fact]
    public async Task GetScansAsync_200_ReturnsScanHistory()
    {
        var client = ClientWith((_, _) => Task.FromResult(Json(HttpStatusCode.OK,
            """[{"id":"22222222-2222-2222-2222-222222222222","trackingNumber":"APX-12345678","scanType":"Delivered","courierId":"courier-1","location":"York","scannedAtUtc":"2026-01-02T12:00:00Z","notes":"signed"}]""")));

        var scans = await client.GetScansAsync("APX-12345678");

        var scan = Assert.Single(scans);
        Assert.Equal("Delivered", scan.ScanType);
        Assert.Equal("courier-1", scan.CourierId);
    }

    // ---------- Products ----------

    [Fact]
    public async Task GetProductsAsync_200_ReturnsList()
    {
        var client = ClientWith((request, _) =>
        {
            Assert.EndsWith("api/products", request.RequestUri!.ToString());
            return Task.FromResult(Json(HttpStatusCode.OK,
                """[{"id":"33333333-3333-3333-3333-333333333333","sku":"PKG-1","name":"Box","category":"Packaging","price":4.5,"taxCategory":"Standard"}]"""));
        });

        var products = await client.GetProductsAsync();

        var product = Assert.Single(products);
        Assert.Equal("PKG-1", product.Sku);
        Assert.Equal("Packaging", product.Category);
    }

    [Fact]
    public async Task GetProductAsync_404_ReturnsNull()
    {
        var client = ClientWith((_, _) => Task.FromResult(Problem(HttpStatusCode.NotFound, "Product was not found")));

        Assert.Null(await client.GetProductAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task CreateProductAsync_409_DuplicateSku_ThrowsConflict()
    {
        var client = ClientWith((_, _) => Task.FromResult(Problem(HttpStatusCode.Conflict, "A product with SKU 'PKG-1' already exists")));

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() =>
            client.CreateProductAsync(new SaveProductRequestDto { Sku = "PKG-1", Name = "Box" }));

        Assert.Equal(HttpStatusCode.Conflict, ex.StatusCode);
        Assert.Contains("already exists", ex.Message);
    }

    [Fact]
    public async Task CreateProductAsync_400_InvalidCategory_ThrowsBadRequest()
    {
        var client = ClientWith((_, _) => Task.FromResult(Problem(HttpStatusCode.BadRequest, "'Weird' is not a valid product category")));

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() =>
            client.CreateProductAsync(new SaveProductRequestDto { Sku = "PKG-2", Name = "Box", Category = "Weird" }));

        Assert.Equal(HttpStatusCode.BadRequest, ex.StatusCode);
    }

    [Fact]
    public async Task UpdateProductAsync_200_ReturnsUpdated()
    {
        var id = Guid.NewGuid();
        var client = ClientWith((request, _) =>
        {
            Assert.Equal("PUT", request.Method.Method);
            Assert.EndsWith($"api/products/{id}", request.RequestUri!.ToString());
            return Task.FromResult(Json(HttpStatusCode.OK,
                $$"""{"id":"{{id}}","sku":"PKG-1","name":"Renamed","category":"Stationery","price":9.99,"taxCategory":"Reduced"}"""));
        });

        var result = await client.UpdateProductAsync(id, new SaveProductRequestDto
        {
            Sku = "PKG-1", Name = "Renamed", Category = "Stationery", Price = 9.99m, TaxCategory = "Reduced"
        });

        Assert.Equal("Renamed", result.Name);
    }

    [Fact]
    public async Task DeleteProductAsync_204_ReturnsTrue()
    {
        var client = ClientWith((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent)));

        Assert.True(await client.DeleteProductAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task DeleteProductAsync_404_ReturnsFalse()
    {
        var client = ClientWith((_, _) => Task.FromResult(Problem(HttpStatusCode.NotFound, "Product was not found")));

        Assert.False(await client.DeleteProductAsync(Guid.NewGuid()));
    }

    // ---------- ApiErrorText ----------

    [Theory]
    [InlineData(HttpStatusCode.BadRequest, "Bad request:")]
    [InlineData(HttpStatusCode.Forbidden, "Access denied:")]
    [InlineData(HttpStatusCode.NotFound, "Not found:")]
    [InlineData(HttpStatusCode.Conflict, "Conflict:")]
    public void ApiErrorText_StatusCodes_ProduceFriendlyPrefixes(HttpStatusCode status, string expectedPrefix)
    {
        var ex = new HttpRequestException($"API error {(int)status}: something went wrong", null, status);

        Assert.StartsWith(expectedPrefix, ApiErrorText.Format(ex));
    }

    [Fact]
    public void ApiErrorText_401_ReturnsSessionExpiredMessage()
    {
        var ex = new HttpRequestException("API error 401: Missing, invalid or expired bearer token", null, HttpStatusCode.Unauthorized);

        Assert.Equal("Your session has expired or is invalid. Please sign in again.", ApiErrorText.Format(ex));
        Assert.True(ApiErrorText.IsUnauthorized(ex));
    }

    [Fact]
    public void ApiErrorText_NoStatus_ReturnsConnectivityMessage()
    {
        var ex = new HttpRequestException("Connection refused");

        Assert.Contains("Unable to reach the API", ApiErrorText.Format(ex));
        Assert.False(ApiErrorText.IsUnauthorized(ex));
    }

    private sealed class FakeHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _responder;

        public FakeHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder)
            => _responder = responder;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => _responder(request, cancellationToken);
    }
}
