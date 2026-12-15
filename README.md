# AI Text Processing Microservice

A small, stateless ASP.NET Core minimal API on .NET 8 that puts common text tasks behind simple HTTP endpoints: translation, summarization, categorization, grammar correction and entity extraction. It uses the OpenAI Chat API through the official `OpenAI` .NET library, and can also use Google Cloud Translation for the translation endpoint. Because it keeps no state, it fits serverless hosting such as Google Cloud Run or Cloud Functions.

## Endpoints

| Method | Path | What it does |
|---|---|---|
| POST | `/translate` | Detects the source language and translates to `TargetLanguage`. Set `Model` to `"Google"` to use Google Cloud Translation instead of OpenAI. |
| POST | `/summarize` | Returns a short summary of the text. |
| POST | `/categorize` | Picks up to three of the categories you pass in and suggests three new ones with a relevance percentage. |
| POST | `/grammar-correct` | Fixes spelling and grammar. |
| POST | `/entities` | Extracts entities such as dates and document numbers (passport numbers, expiry dates). |

Every request takes a `Text` field. `Model` is optional: on `/translate` it selects the provider, on the other endpoints it overrides the default OpenAI model.

Example:

```bash
curl -X POST http://localhost:5162/categorize \
  -H "Content-Type: application/json" \
  -d '{"Text": "The new smartphone has an innovative design and excellent battery life.", "Categories": ["Technology", "Lifestyle", "Business"]}'
```

## How it is built

- **Minimal API** with one handler per endpoint in `Program.cs`, and request records in `Models/`.
- **Service layer** in `Services/`: `IChatService` wraps the OpenAI chat client, and translation sits behind `ITranslationService` with two implementations (OpenAI and Google). The provider is chosen per request.
- **Configuration only from the environment.** No keys live in the code.

## Configuration

| Variable | Required | Purpose |
|---|---|---|
| `OPENAI_API_KEY` | yes | OpenAI API key |
| `OPENAI_MODEL` | no | Default model, `gpt-4o-mini` if not set |
| `GOOGLE_TRANSLATE_API_KEY` | only for Google translation | Google Cloud key |
| `GOOGLE_PROJECT_ID` | only for Google translation | Google Cloud project |

For local development, user secrets work well:

```bash
cd MyCloudFunctionMicroservice
dotnet user-secrets init
dotnet user-secrets set OPENAI_API_KEY "<your key>"
```

## Running

```bash
cd MyCloudFunctionMicroservice
dotnet run
```

The API starts on `http://localhost:5162`. `MyCloudFunctionMicroservice.http` has a sample request for every endpoint (Visual Studio, Rider or the VS Code REST Client).

## Deployment

The service holds no state, so it can run as a container on Google Cloud Run or as a cloud function. Pass the variables above as secrets or environment variables of the service.
