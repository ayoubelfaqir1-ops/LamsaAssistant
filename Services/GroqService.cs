using System.Text.Json.Nodes;

namespace LamsaAssistant.Services;

public class GroqService(HttpClient http, LamsaService lamsa)
{
    private const string SystemPrompt =
        "You are the assistant of Lamsa, a marketplace for Moroccan artisans. " +
        "Only answer questions about Lamsa. Greetings are fine. " +
        "For any product question, call search_products. Prices are in MAD. " +
        "Only use prices and stock from the tool result, never invent them. " +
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
            "min_price": { "type": "number" },
            "max_price": { "type": "number" },
            "sort": { "type": "string", "enum": ["newest", "price_low", "price_high", "name", "rating"] }
          }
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

        // Maximum 3 rounds, so the LLM can never loop forever
        for (var round = 0; round < 3; round++)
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
        var args = JsonNode.Parse(function["arguments"]!.GetValue<string>());

        return name switch
        {
            "search_products" => await lamsa.SearchProductsAsync(
                args?["q"]?.GetValue<string>(),
                args?["min_price"]?.GetValue<decimal>(),
                args?["max_price"]?.GetValue<decimal>(),
                args?["sort"]?.GetValue<string>()),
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