var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var groqKey = builder.Configuration["Groq:ApiKey"]
    ?? throw new InvalidOperationException("Groq:ApiKey is missing");

builder.Services.AddHttpClient<LamsaAssistant.Services.GroqService>(client =>
{
    client.BaseAddress = new Uri("https://api.groq.com/openai/v1/");
    client.DefaultRequestHeaders.Authorization = new("Bearer", groqKey);
});

builder.Services.AddHttpClient<LamsaAssistant.Services.LamsaService>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Lamsa:BaseUrl"]!);
    client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
});

var geminiKey = builder.Configuration["Gemini:ApiKey"]
    ?? throw new InvalidOperationException("Gemini:ApiKey is missing");

builder.Services.AddHttpClient("gemini", client =>
{
    client.BaseAddress = new Uri("https://generativelanguage.googleapis.com/v1beta/");
    client.DefaultRequestHeaders.Add("x-goog-api-key", geminiKey);
});

// One shared instance, so the FAQ vectors are calculated only once
builder.Services.AddSingleton<LamsaAssistant.Services.FaqService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
