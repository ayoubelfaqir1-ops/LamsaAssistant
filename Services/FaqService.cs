using System.Text.Json.Nodes;

namespace LamsaAssistant.Services;

// RAG: finds the FAQ texts that are closest in meaning to the question
public class FaqService(IHttpClientFactory httpFactory)
{
    private const string Model = "models/gemini-embedding-2";

    // These texts follow the rules in the Lamsa code
    private static readonly (string Title, string Text)[] Faqs =
    [
        ("Payment", "At checkout, you can choose cash on delivery or card. Cash is the default."),
        ("Cancel an order", "You can cancel an order only while its status is pending."),
        ("Order status", "An order goes through these steps: pending, processing, shipped, delivered."),
        ("Auctions", "The first bid must be at least the starting price. Each new bid must be higher than the current price. You can withdraw your bid while the auction is active."),
        ("Sell on Lamsa", "To sell, register with the artisan role. An admin must approve your artisan profile first.")
    ];

    // Filled on the first question, then reused
    private float[][]? _faqVectors;

    public async Task<string> SearchAsync(string question)
    {
        try
        {
            _faqVectors ??= await EmbedAsync(
                Faqs.Select(f => $"title: {f.Title} | text: {f.Text}"));

            var questionVector = (await EmbedAsync(
                [$"task: search result | query: {question}"]))[0];

            var best = Faqs
                .Select((faq, i) => (faq, score: Similarity(questionVector, _faqVectors[i])))
                .OrderByDescending(x => x.score)
                .Take(2)
                .Select(x => $"{x.faq.Title}: {x.faq.Text}");

            return string.Join("\n", best);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return "Error: the FAQ search is not available right now.";
        }
    }

    // The vectors have length 1, so the dot product is the cosine similarity
    private static float Similarity(float[] a, float[] b) =>
        a.Zip(b, (x, y) => x * y).Sum();

    // Turns each text into a vector: 768 numbers that represent its meaning
    private async Task<float[][]> EmbedAsync(IEnumerable<string> texts)
    {
        var body = new
        {
            requests = texts.Select(text => new
            {
                model = Model,
                content = new { parts = new[] { new { text } } },
                output_dimensionality = 768
            }).ToArray()
        };

        var http = httpFactory.CreateClient("gemini");
        var response = await http.PostAsJsonAsync($"{Model}:batchEmbedContents", body);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadFromJsonAsync<JsonNode>();
        return json!["embeddings"]!.AsArray()
            .Select(e => e!["values"]!.AsArray().Select(v => v!.GetValue<float>()).ToArray())
            .ToArray();
    }
}
