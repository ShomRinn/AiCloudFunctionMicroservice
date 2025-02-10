using OpenAI.Chat;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MyCloudFunctionMicroservice.Models;
using MyCloudFunctionMicroservice.Services;

var builder = WebApplication.CreateBuilder(args);

// Optionally set configuration values (or use launchSettings.json/environment variables)
builder.Configuration["OPENAI_API_KEY"] = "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";
builder.Configuration["GOOGLE_TRANSLATE_API_KEY"] = "AIzaSyAiaksLMHstFHjCgWuhK6CRPgPbR8lFdp4";
builder.Configuration["GOOGLE_PROJECT_ID"] = "ai-microservice-443307";
builder.Configuration["GEMINI_API_KEY"] = "AIzaSyCHRR3vma60H0RW61t3lku5tSZaC6eMTec";
builder.Configuration["GEMINI_BASE_URL"] = "https://generativelanguage.googleapis.com/v1beta/models/gemini-1.5-flash:generateContent";
builder.Configuration["DEEPSEEK_API_KEY"] = "sk-1b3d91701604478ebd309e7256931144";

// Register API explorer and Swagger services
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Register required services
builder.Services.AddTransient<IChatService, OpenAiChatService>();
builder.Services.AddTransient<OpenAiTranslationService>();
builder.Services.AddHttpClient<GoogleTranslateService>();
builder.Services.AddTransient<GoogleTranslateService>();
builder.Services.AddHttpClient<GeminiTranslationService>();
builder.Services.AddTransient<GeminiTranslationService>();

// Добавлен только DeepSeek
builder.Services.AddHttpClient<DeepSeekChatService>();
builder.Services.AddTransient<DeepSeekChatService>();
builder.Services.AddHttpClient<DeepSeekTranslationService>();
builder.Services.AddTransient<DeepSeekTranslationService>();

var app = builder.Build();

// Enable Swagger middleware in development environment
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Translation endpoint
app.MapPost("/translate", (TranslateRequest req, IServiceProvider serviceProvider, ILogger<Program> logger) =>
{
    try
    {
        ITranslationService translationService;

        if (!string.IsNullOrEmpty(req.Model))
        {
            if (req.Model.Equals("Google", StringComparison.OrdinalIgnoreCase))
            {
                translationService = serviceProvider.GetRequiredService<GoogleTranslateService>();
            }
            else if (req.Model.Equals("Gemini", StringComparison.OrdinalIgnoreCase))
            {
                translationService = serviceProvider.GetRequiredService<GeminiTranslationService>();
            }
            else if (req.Model.Equals("DeepSeek", StringComparison.OrdinalIgnoreCase))
            {
                translationService = serviceProvider.GetRequiredService<DeepSeekTranslationService>();
            }
            else
            {
                translationService = serviceProvider.GetRequiredService<OpenAiTranslationService>();
            }
        }
        else
        {
            translationService = serviceProvider.GetRequiredService<OpenAiTranslationService>();
        }

        var translation = translationService.Translate(req.Text, req.TargetLanguage);
        return Results.Json(new { translation });
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Error in translation endpoint");
        return Results.Problem("Translation error: " + ex.Message);
    }
});

// Chat endpoint
app.MapPost("/chat", (ChatRequest req, IServiceProvider serviceProvider, ILogger<Program> logger) =>
{
    try
    {
        object chatService;

        if (!string.IsNullOrEmpty(req.Model) && req.Model.StartsWith("gemini", StringComparison.OrdinalIgnoreCase))
        {
            chatService = serviceProvider.GetRequiredService<IGeminiChatService>();
        }
        else if (!string.IsNullOrEmpty(req.Model) && req.Model.Equals("DeepSeek", StringComparison.OrdinalIgnoreCase))
        {
            chatService = serviceProvider.GetRequiredService<DeepSeekChatService>();
        }
        else
        {
            chatService = serviceProvider.GetRequiredService<IChatService>();
        }

        string response;

        if (chatService is IChatService openAiService)
        {
            response = openAiService.GetCompletion(req.Prompt, req.Model);
        }
        else if (chatService is IGeminiChatService geminiService)
        {
            response = geminiService.GetCompletion(req.Prompt, req.Model);
        }
        else
        {
            throw new InvalidOperationException("No valid chat service found.");
        }

        return Results.Json(new { response });
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Chat processing error");
        return Results.Problem("Chat error: " + ex.Message);
    }
});

// Summarization endpoint
app.MapPost("/summarize", (SummarizeRequest req, IChatService chatService, ILogger<Program> logger) =>
{
    try
    {
        string prompt = $"Summarize the following text in 3-5 sentences: {req.Text}";
        var reply = chatService.GetCompletion(prompt, req.Model);
        return Results.Json(new { summary = reply });
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Error in summarization endpoint");
        return Results.Problem("Summarization error: " + ex.Message);
    }
});

// Grammar correction endpoint
app.MapPost("/grammar-correct", (GrammarRequest req, IChatService chatService, ILogger<Program> logger) =>
{
    try
    {
        string prompt = $"Correct the spelling and grammar of the following text: {req.Text}";
        var reply = chatService.GetCompletion(prompt, req.Model);
        return Results.Json(new { correctedText = reply });
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Error in grammar correction endpoint");
        return Results.Problem("Grammar correction error: " + ex.Message);
    }
});

// Entity recognition endpoint
app.MapPost("/entities", (EntitiesRequest req, IChatService chatService, ILogger<Program> logger) =>
{
    try
    {
        string prompt =
            "Extract key dates and document numbers from the following text. " +
            "This includes expiration dates, issuance dates, passport numbers, identification numbers, and similar items. " +
            "Return only a JSON array of objects, where each object has two keys: \"entity\" (the extracted value) and \"type\" (a string indicating the type, e.g. 'date', 'expiration date', 'passport number'). " +
            "Do not include any additional text, explanations, or markdown formatting. " +
            $"Text: {req.Text}.";

        var reply = chatService.GetCompletion(prompt, req.Model);
        return Results.Json(new { entities = reply });
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Error in entity recognition endpoint");
        return Results.Problem("Entity recognition error: " + ex.Message);
    }
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.Run();