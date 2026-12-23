# AddressParser

A .NET Web API that turns a free-text Indian address into structured JSON using a local LLM through [Ollama](https://ollama.com). Addresses are processed on your machine, with no cloud API key.

## Tech stack

- ASP.NET Core minimal API
- [OllamaSharp](https://github.com/awaescher/OllamaSharp) with `Microsoft.Extensions.AI`
- Ollama with the `llama3.2` model

## Prerequisites

- .NET SDK matching `TargetFramework` in `AddressParser.csproj`
- Ollama, running on `http://localhost:11434`

## Getting started

```powershell
git clone https://github.com/<your-username>/AddressParser.git
cd AddressParser
ollama pull llama3.2
dotnet run --urls http://localhost:5226
```

## HTTPS redirect warning

When running on HTTP only, you may see `Failed to determine the https port for redirect`. For local development, redirect only outside the `Development` environment. In `Program.cs`:

```csharp
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
```

To run with HTTPS locally instead (needs an `https` profile in `Properties/launchSettings.json`):

```powershell
dotnet dev-certs https --trust
dotnet run --launch-profile https
```

In production, keep HTTPS and set `ASPNETCORE_HTTPS_PORT`, or handle the redirect at your reverse proxy.

## API

### `POST /parse`

Request:

```json
{ "text": "Flat 143, HappyHomes Residency, 5th Cross, 1st Main Road, Koramangala 4th Block, Bengaluru, Karnataka 560034, India" }
```

Sample response (model output can vary):

```json
{
  "flat": "143",
  "buildingName": "HappyHomes Residency",
  "cross": "5th Cross",
  "road": "1st Main Road",
  "areaName": "Koramangala",
  "block": "4th Block",
  "city": "Bengaluru",
  "state": "Karnataka",
  "postalCode": "560034",
  "country": "India"
}
```

PowerShell:

```powershell
Invoke-RestMethod http://localhost:5226/parse -Method Post -ContentType "application/json" -Body '{"text":"12 MG Road, Pune 411001"}'
```

| Status | Meaning |
|---|---|
| 200 | Address parsed |
| 400 | Invalid request JSON |
| 422 | Model reply could not be parsed |
| 500 | Server error, for example Ollama is not running |

## How parsing works

- The LLM extracts the fields, with temperature set to 0 for more consistent results.
- A regex then pulls the block (for example `4th Block` or `Block C`) out of the input and removes it from `areaName`.
- The prompt is written for Indian addresses.

## Limitations

- Non-Indian addresses are not reliably rejected, because this is not enforced in code.
- The model may guess or misplace fields, so validate results before relying on them.
- There is no authentication or rate limiting. Do not expose this API publicly as it is.

## Roadmap

- [ ] Move the Ollama URL and model name to `appsettings.json`
- [ ] Validate input and postal codes
- [ ] Add unit and integration tests
- [ ] Add a Dockerfile
