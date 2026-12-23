using System.Globalization;
using Microsoft.AspNetCore.WebUtilities;

namespace LamsaAssistant.Services;

public class LamsaService(HttpClient http)
{
    public async Task<string> SearchProductsAsync(
        string? q, decimal? minPrice, decimal? maxPrice, string? sort)
    {
        var query = new Dictionary<string, string?>
        {
            ["q"] = q,
            // The API rejects max_price without min_price, so we default to 0
            ["min_price"] = (minPrice ?? 0).ToString(CultureInfo.InvariantCulture),
            ["max_price"] = maxPrice?.ToString(CultureInfo.InvariantCulture),
            ["sort"] = sort,
            ["per_page"] = "5"
        };

        var url = QueryHelpers.AddQueryString("products", query);
        var response = await http.GetAsync(url);

        if (!response.IsSuccessStatusCode)
            return "Error: the product search failed.";

        return await response.Content.ReadAsStringAsync();
    }
}