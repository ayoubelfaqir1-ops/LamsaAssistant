using System.Globalization;
using System.Net;
using Microsoft.AspNetCore.WebUtilities;

namespace LamsaAssistant.Services;

// Calls the public, read-only endpoints of the Lamsa API
public class LamsaService(HttpClient http)
{
    public Task<string> SearchProductsAsync(
        string? q, string? category, decimal? minPrice, decimal? maxPrice, string? sort)
    {
        var query = new Dictionary<string, string?>
        {
            ["q"] = q,
            ["category"] = category,
            // The API rejects max_price without min_price, so we default to 0
            ["min_price"] = (minPrice ?? 0).ToString(CultureInfo.InvariantCulture),
            ["max_price"] = maxPrice?.ToString(CultureInfo.InvariantCulture),
            ["sort"] = sort,
            ["per_page"] = "5"
        };

        return GetAsync(QueryHelpers.AddQueryString("products", query));
    }

    public Task<string> GetProductAsync(string slug) =>
        GetAsync($"products/{Uri.EscapeDataString(slug)}");

    public Task<string> ListCategoriesAsync() => GetAsync("categories");

    public Task<string> ListAuctionsAsync() => GetAsync("auctions?per_page=5");

    // Returns the JSON as text, or an error message that the LLM can explain to the user
    private async Task<string> GetAsync(string url)
    {
        try
        {
            using var response = await http.GetAsync(url);

            if (response.StatusCode == HttpStatusCode.NotFound)
                return "Error: not found.";

            if (response.StatusCode == HttpStatusCode.UnprocessableEntity)
                return "Error: invalid search filter. Check the category slug with list_categories.";

            if (!response.IsSuccessStatusCode)
                return "Error: the Lamsa API returned an error.";

            return await response.Content.ReadAsStringAsync();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return "Error: the Lamsa API is not available right now.";
        }
    }
}
