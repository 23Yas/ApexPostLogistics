using System.Net.Http.Json;
using Week7.Blazor.Client.Models;

namespace Week7.Blazor.Client.Services;

public sealed class ProductService(HttpClient httpClient)
{
    private const string Endpoint = "api/products";

    public async Task<List<ProductDto>> GetAllAsync(CancellationToken ct = default) =>
        await httpClient.GetFromJsonAsync<List<ProductDto>>(Endpoint, ct) ?? [];

    public async Task<ProductDto?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        using var response = await httpClient.GetAsync($"{Endpoint}/{id}", ct);

        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ProductDto>(cancellationToken: ct);
    }

    public async Task CreateAsync(ProductDto product, CancellationToken ct = default)
    {
        using var response = await httpClient.PostAsJsonAsync(Endpoint, product, ct);
        response.EnsureSuccessStatusCode();
    }

    public async Task UpdateAsync(Guid id, ProductDto product, CancellationToken ct = default)
    {
        using var response = await httpClient.PutAsJsonAsync($"{Endpoint}/{id}", product, ct);
        response.EnsureSuccessStatusCode();
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        using var response = await httpClient.DeleteAsync($"{Endpoint}/{id}", ct);
        response.EnsureSuccessStatusCode();
    }
}
