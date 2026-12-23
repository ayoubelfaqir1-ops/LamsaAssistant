# LamsaAssistant

A small C# chatbot API for Lamsa, my marketplace project for Moroccan artisans.
This is my first C# project. My main stack is Java/Spring Boot and Laravel.

## Working now
- ASP.NET Core Web API with `POST /chat`
- LLM tool calling: the model chooses when to search products
- Live integration with my Lamsa REST API (Laravel)
- Read-only: no orders, no bids
- API key stored in .NET user-secrets

## In progress
- FAQ search with embeddings (RAG)

## Run
Requires the .NET 11 SDK and a Groq API key.

    dotnet user-secrets set "Groq:ApiKey" "YOUR_KEY"
    dotnet run
