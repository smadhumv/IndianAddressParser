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
git clone https://github.com/<your-username>/IndianAddressParser.git
cd IndianAddressParser
ollama pull llama3.2
dotnet run --launch-profile http
```

## HTTP and HTTPS

| Profile | Command | URL |
|---|---|---|
| `http` | `dotnet run --launch-profile http` | `http://localhost:5226` |
| `https` | `dotnet run --launch-profile https` | `https://localhost:7213` |

Ports come from `Properties/launchSettings.json`, so yours may differ. Trust the development certificate once before using HTTPS:

```powershell
dotnet dev-certs https --trust
```

HTTPS redirection is turned off in the `Development` environment:

```csharp
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    app.UseHttpsRedirection();
}
```

Common problems:

- `307 Temporary Redirect` on HTTP: redirection is still enabled, or the app is not running in `Development`.
- `SEC_E_INVALID_TOKEN` from curl: `https://` was used on the HTTP port.
- `Failed to determine the https port for redirect`: redirection is enabled but no HTTPS port is configured.

In production, set `ASPNETCORE_HTTPS_PORT` or handle the redirect at your reverse proxy.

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

Command Prompt:

```cmd
curl -i -X POST http://localhost:5226/parse -H "Content-Type: application/json" -d "{\"text\":\"12 MG Road, Pune 411001\"}"
```

| Status | Meaning |
|---|---|
| 200 | Address parsed |
| 400 | Invalid request JSON, or `text` is missing or blank |
| 422 | Model reply could not be parsed, or the text does not look like an address |
| 500 | Server error, for example Ollama is not running |

### Invalid input

Blank text is rejected before the model is called:

```json
{ "text": "   " }
```

Response (`400 Bad Request`):

```json
"Address text is required."
```

Text that is not an address:

```json
{ "text": "Hello Ollama" }
```

Expected response (`422 Unprocessable Entity`):

```json
"The text does not look like an address."
```

## How parsing works

1. Blank input is rejected.
2. The LLM extracts the fields, with temperature set to 0 for more consistent results.
3. A regex pulls the block (for example `4th Block` or `Block C`) out of the input and removes it from `areaName`.
4. Any value that is `"null"` or does not appear in the input (ignoring case) is set to `null`.
5. At least two of `road`, `areaName`, `city`, `state` and `postalCode` must remain, otherwise the request is rejected.

## Limitations

- Values the model expands or corrects (for example `blr` to `Bengaluru`) are dropped.
- The check in step 4 does not confirm that a value is in the correct field.
- Non-address text can still pass if the model splits it into two or more location fields.
- The prompt targets Indian addresses, but non-Indian addresses are not rejected in code.
- PIN codes are not validated.
- There is no authentication or rate limiting. Do not expose this API publicly as it is.

## Roadmap

- [ ] Move the Ollama URL and model name to `appsettings.json`
- [ ] Validate PIN codes and reject non-Indian addresses
- [ ] Add unit and integration tests
- [ ] Add a Dockerfile
