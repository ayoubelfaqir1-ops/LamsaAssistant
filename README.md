# LamsaAssistant

A small C# chatbot API for Lamsa, my marketplace project for Moroccan artisans.
This is my first C# project. My main stack is Java/Spring Boot and Laravel.

## Working now
- ASP.NET Core Web API with `POST /chat`
- LLM tool calling: the model chooses which tool to use, and can chain them
- Live integration with my Lamsa REST API (Laravel)
- Read-only: no orders, no bids
- API key stored in .NET user-secrets

## Tools

| Tool | Lamsa endpoint |
|---|---|
| `search_products` | `GET /products` (keyword, category, price, sort) |
| `get_product` | `GET /products/{slug}` |
| `list_categories` | `GET /categories` |
| `list_auctions` | `GET /auctions` |

## In progress
- FAQ search with embeddings (RAG)

## Run
Requires the .NET 11 SDK and a Groq API key.

    dotnet user-secrets set "Groq:ApiKey" "YOUR_KEY"
    dotnet run
