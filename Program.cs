using System.Text.RegularExpressions;
using Microsoft.Extensions.AI;
using OllamaSharp;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddControllers();

builder.Services.AddSingleton<IChatClient>(
    new OllamaApiClient(new Uri("http://localhost:11434"), "llama3.2"));

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

var summaries = new[]
{
    "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
};

app.MapGet("/weatherforecast", () =>
{
    var forecast =  Enumerable.Range(1, 5).Select(index =>
        new WeatherForecast
        (
            DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
            Random.Shared.Next(-20, 55),
            summaries[Random.Shared.Next(summaries.Length)]
        ))
        .ToArray();
    return forecast;
})
.WithName("GetWeatherForecast");

app.MapPost("/parse", async (AddressRequest req, IChatClient chat, CancellationToken ct) =>
{
    var prompt = $"""
        Parse this Indian address.
        Rules:
        - Put the block in Block and do not repeat it in AreaName.
          Example: "HSR Layout 2nd Block" gives AreaName "HSR Layout", Block "2nd Block".
        - Do not invent information. Use null if a field is missing.

        Address: {req.Text}
        """;

    var response = await chat.GetResponseAsync<Address>(
        prompt, options: new ChatOptions { Temperature = 0 }, cancellationToken: ct);

    if (!response.TryGetResult(out var address))
        return Results.UnprocessableEntity("Could not parse the address.");

    var block = Regex.Match(req.Text,
        @"\b(\d+(st|nd|rd|th)?\s+Block|[A-Z]\s+Block|Block\s+([A-Z]|\d+))\b",
        RegexOptions.IgnoreCase);

    if (block.Success)
    {
        address = address with
        {
            Block = block.Value,
            AreaName = address.AreaName?
                .Replace(block.Value, "", StringComparison.OrdinalIgnoreCase)
                .Trim(' ', ',')
        };
    }

    return Results.Ok(address);
});

app.Run();

record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}

record AddressRequest(string Text);
record Address(string? Flat, string? BuildingName, string? Cross, string? Road, string? AreaName, string? Block, string? City, string? State, string? PostalCode, string? Country);

