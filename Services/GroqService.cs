using System.Text.Json.Nodes;

namespace LamsaAssistant.Services;

public class GroqService(HttpClient http, LamsaService lamsa, FaqService faq)
{
    private const string SystemPrompt =
        "You are the assistant of Lamsa, a marketplace for Moroccan artisans. " +
        "Only answer questions about Lamsa. Greetings are fine. " +
        "Always use the tools for products, categories and auctions. Prices are in MAD. " +
        "For questions about how Lamsa works (payment, orders, bidding rules, selling), use search_faq. " +
        "If the FAQ result does not answer the question, say you don't know. " +
        "Never mention pages, policies or contacts that are not in the tool results. " +
        "Only use facts from the tool results, never invent a price or a stock number. " +
        "There is no sales data: for best sellers, say so and offer the top-rated products (sort=rating). " +
        "If nothing is found or the search fails, say so. " +
        "You cannot place orders or bids. Keep answers short, in plain text.";

    private const string ToolsJson = """
    [{
      "type": "function",
      "function": {
        "name": "search_products",
        "description": "Search products on Lamsa. Omit parameters the user did not give.",
        "parameters": {
          "type": "object",
          "properties": {
            "q": { "type": "string", "description": "One singular English keyword, e.g. vase" },
            "category": { "type": "string", "description": "Category slug from list_categories, e.g. pottery" },
            "min_price": { "type": "number" },
            "max_price": { "type": "number" },
            "sort": { "type": "string", "enum": ["newest", "price_low", "price_high", "name", "rating"] }
          }
        }
      }
    },
    {
      "type": "function",
      "function": {
        "name": "get_product",
        "description": "Get one product: description, stock, artisan, store and reviews. Get the slug from search_products first.",
        "parameters": {
          "type": "object",
          "properties": { "slug": { "type": "string" } },
          "required": ["slug"]
        }
      }
    },
    {
      "type": "function",
      "function": {
        "name": "list_categories",
        "description": "List all categories with their slug and number of products.",
        "parameters": { "type": "object", "properties": {} }
      }
    },
    {
      "type": "function",
      "function": {
        "name": "list_auctions",
        "description": "List auctions with their status, current price and end date.",
        "parameters": { "type": "object", "properties": {} }
      }
    },
    {
      "type": "function",
      "function": {
        "name": "search_faq",
        "description": "Search the Lamsa FAQ: payment, order status, cancellation, bidding rules, selling.",
        "parameters": {
          "type": "object",
          "properties": {
            "question": { "type": "string", "description": "The user's question, in English" }
          },
          "required": ["question"]
        }
      }
    }]
    """;

    public async Task<string> AskAsync(string message)
    {
        var messages = new JsonArray
        {
            new JsonObject { ["role"] = "system", ["content"] = SystemPrompt },
            new JsonObject { ["role"] = "user", ["content"] = message }
        };

        // Maximum 5 rounds, so the LLM can chain tools but never loop forever
        for (var round = 0; round < 5; round++)
        {
            var reply = await CallGroqAsync(messages);
            var toolCalls = reply["tool_calls"]?.AsArray();

            // No tool requested: this is the final answer
            if (toolCalls is null || toolCalls.Count == 0)
                return reply["content"]?.GetValue<string>() ?? "No answer.";

            messages.Add(new JsonObject
            {
                ["role"] = "assistant",
                ["tool_calls"] = toolCalls.DeepClone()
            });

            foreach (var call in toolCalls)
            {
                messages.Add(new JsonObject
                {
                    ["role"] = "tool",
                    ["tool_call_id"] = call!["id"]!.GetValue<string>(),
                    ["content"] = await RunToolAsync(call["function"]!)
                });
            }
        }

        return "Sorry, I could not find an answer.";
    }

    private async Task<string> RunToolAsync(JsonNode function)
    {
        var name = function["name"]!.GetValue<string>();
        var json = function["arguments"]?.GetValue<string>();
        var args = JsonNode.Parse(string.IsNullOrWhiteSpace(json) ? "{}" : json);

        return name switch
        {
            "search_products" => await lamsa.SearchProductsAsync(
                args?["q"]?.GetValue<string>(),
                args?["category"]?.GetValue<string>(),
                args?["min_price"]?.GetValue<decimal>(),
                args?["max_price"]?.GetValue<decimal>(),
                args?["sort"]?.GetValue<string>()),
            "get_product" => await lamsa.GetProductAsync(
                args?["slug"]?.GetValue<string>() ?? ""),
            "list_categories" => await lamsa.ListCategoriesAsync(),
            "list_auctions" => await lamsa.ListAuctionsAsync(),
            "search_faq" => await faq.SearchAsync(
                args?["question"]?.GetValue<string>() ?? ""),
            _ => "Error: unknown tool."
        };
    }

    private async Task<JsonNode> CallGroqAsync(JsonArray messages)
    {
        var body = new JsonObject
        {
            ["model"] = "openai/gpt-oss-120b",
            ["messages"] = messages.DeepClone(),
            ["tools"] = JsonNode.Parse(ToolsJson)
        };

        var response = await http.PostAsJsonAsync("chat/completions", body);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadFromJsonAsync<JsonNode>();
        return json!["choices"]![0]!["message"]!;
    }
}
