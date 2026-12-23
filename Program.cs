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
