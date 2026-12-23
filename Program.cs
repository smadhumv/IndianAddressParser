using System.Text.RegularExpressions;
using Microsoft.Extensions.AI;
using OllamaSharp;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddSingleton<IChatClient>(
    new OllamaApiClient(new Uri("http://localhost:11434"), "llama3.2"));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    app.UseHttpsRedirection();
}

app.MapPost("/parse", async (AddressRequest req, IChatClient chat, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(req.Text))
        return Results.BadRequest("Address text is required.");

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

    // Keep only values that really appear in the input
    string? Clean(string? v)
    {
        v = v?.Trim();
        return string.IsNullOrEmpty(v)
            || v.Equals("null", StringComparison.OrdinalIgnoreCase)
            || !req.Text.Contains(v, StringComparison.OrdinalIgnoreCase)
                ? null
                : v;
    }

    address = new Address(
        Clean(address.Flat), Clean(address.BuildingName), Clean(address.Cross),
        Clean(address.Road), Clean(address.AreaName), Clean(address.Block),
        Clean(address.City), Clean(address.State), Clean(address.PostalCode),
        Clean(address.Country));

    // A real address needs at least two location fields
    var found = new[] { address.Road, address.AreaName, address.City, address.State, address.PostalCode }
        .Count(v => v is not null);

    return found >= 2
        ? Results.Ok(address)
        : Results.UnprocessableEntity("The text does not look like an address.");
});

app.Run();

record AddressRequest(string Text);
record Address(string? Flat, string? BuildingName, string? Cross, string? Road, string? AreaName,
    string? Block, string? City, string? State, string? PostalCode, string? Country);