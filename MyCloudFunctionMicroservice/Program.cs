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
builder.Configuration["OPENAI_API_KEY"] = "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"; // Replace with your actual API key
// builder.Configuration["OPENAI_MODEL"] = "gpt-4o-mini"; // Optional default for OpenAI
builder.Configuration["GOOGLE_TRANSLATE_API_KEY"] = "AIzaSyAP0D2Z7g9xgdNj9HYxrp-Qfx7IRhoe5qM"; // Replace with your actual Google API key
builder.Configuration["GOOGLE_PROJECT_ID"] = "ai-microservice-443307"; // Your Google Cloud project ID
builder.Configuration["GEMINI_API_KEY"] = "AIzaSyAiaksLMHstFHjCgWuhK6CRPgPbR8lFdp4"; //  Gemini API key


// Register the IChatService implementation so that OpenAiTranslationService can get it.
builder.Services.AddTransient<IChatService, OpenAiChatService>();
builder.Services.AddHttpClient<GeminiChatService>();
builder.Services.AddTransient<GeminiChatService>();

// Register both translation service implementations
builder.Services.AddTransient<OpenAiTranslationService>();
builder.Services.AddHttpClient<GoogleTranslateService>(); // GoogleTranslateService requires HttpClient
builder.Services.AddTransient<GoogleTranslateService>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Translation endpoint using the "Model" property as the provider indicator.
app.MapPost("/translate", (TranslateRequest req, IServiceProvider serviceProvider, ILogger<Program> logger) =>
{
    try
    {
        ITranslationService translationService;

        // If the Model field is provided and equals "Google", use GoogleTranslateService.
        if (!string.IsNullOrEmpty(req.Model) && req.Model.Equals("Google", StringComparison.OrdinalIgnoreCase))
        {
            translationService = serviceProvider.GetRequiredService<GoogleTranslateService>();
        }
        else
        {
            // Otherwise, default to OpenAI-based translation.
            translationService = serviceProvider.GetRequiredService<OpenAiTranslationService>();
        }

        var translation = translationService.Translate(req.Text, req.TargetLanguage);
        return Results.Json(new { translation = translation });
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Error in translation endpoint");
        return Results.Problem("Translation error: " + ex.Message);
    }
});

app.MapPost("/chat", (ChatRequest req, IServiceProvider serviceProvider, ILogger<Program> logger) =>
{
	try
	{
		IChatService chatService = req.Model?.StartsWith("gemini", StringComparison.OrdinalIgnoreCase) == true
			? serviceProvider.GetRequiredService<GeminiChatService>()
			: serviceProvider.GetRequiredService<OpenAiChatService>();

		var response = chatService.GetCompletion(req.Prompt, req.Model);
		return Results.Json(new { response });
	}
	catch (Exception ex)
	{
		logger.LogError(ex, "Chat processing error");
		return Results.Problem("Chat error: " + ex.Message);
	}
});


// Summarization endpoint using IChatService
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

// Categorization endpoint using IChatService (remains unchanged)
app.MapPost("/categorize", (CategorizeRequest req, IChatService chatService, ILogger<Program> logger) =>
{
    try
    {
        // Combine the provided categories into a comma-separated string.
        string providedCategories = string.Join(", ", req.Categories);
        string prompt =
            "Evaluate the following text and the provided categories. " +
            "For the provided categories, rate each based on its relevance to the text and return up to 3 of these categories with a percentage score indicating their relevance (if fewer than 3 are provided, return all of them). " +
            "Additionally, suggest 3 new categories that are relevant to the text, each with a percentage score. " +
            "Return a JSON object with two keys: \"providedCategories\" and \"suggestedCategories\". " +
            "\"providedCategories\" should be a JSON array of objects (each object having keys \"category\" and \"percentage\"). " +
            "\"suggestedCategories\" should be a JSON array of exactly 3 objects (each with keys \"category\" and \"percentage\"). " +
            "Do not include any extra text, explanations, or markdown formatting. " +
            $"Text: {req.Text}. Provided Categories: {providedCategories}.";

        var reply = chatService.GetCompletion(prompt, req.Model);
        return Results.Json(new { categorization = reply });
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Error in categorization endpoint");
        return Results.Problem("Categorization error: " + ex.Message);
    }
});

// Grammar correction endpoint using IChatService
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

// Entity recognition endpoint using IChatService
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
