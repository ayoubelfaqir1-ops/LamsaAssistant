# LamsaAssistant

A small C# chatbot API for Lamsa, my marketplace project for Moroccan artisans.
This is my first C# project. My main stack is Java/Spring Boot and Laravel.

## Working now
- ASP.NET Core Web API with `POST /chat`
- LLM tool calling: the model chooses which tool to use, and can chain them
- RAG: FAQ search with Gemini embeddings and cosine similarity
- Live integration with my Lamsa REST API (Laravel)
- Read-only: no orders, no bids
- API keys stored in .NET user-secrets

## Tools

| Tool | Source |
|---|---|
| `search_products` | `GET /products` (keyword, category, price, sort) |
| `get_product` | `GET /products/{slug}` |
| `list_categories` | `GET /categories` |
| `list_auctions` | `GET /auctions` |
| `search_faq` | FAQ texts in memory (RAG) |

## Run
Requires the .NET 11 SDK and API keys for Groq (chat) and Gemini (embeddings).

    dotnet user-secrets set "Groq:ApiKey" "YOUR_KEY"
    dotnet user-secrets set "Gemini:ApiKey" "YOUR_KEY"
    dotnet run
