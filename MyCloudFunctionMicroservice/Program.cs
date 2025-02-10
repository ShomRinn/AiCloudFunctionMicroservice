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
builder.Configuration["OPENAI_API_KEY"] = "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"; // Replace with your actual OpenAI API key
// builder.Configuration["OPENAI_MODEL"] = "gpt-4o-mini"; // Optional default for OpenAI
builder.Configuration["GOOGLE_TRANSLATE_API_KEY"] = "AIzaSyAiaksLMHstFHjCgWuhK6CRPgPbR8lFdp4"; // Replace with your actual Google Translate API key
builder.Configuration["GOOGLE_PROJECT_ID"] = "ai-microservice-443307"; // Your Google Cloud project ID
builder.Configuration["GEMINI_API_KEY"] = "AIzaSyCHRR3vma60H0RW61t3lku5tSZaC6eMTec"; // Replace with your Gemini API key
builder.Configuration["GEMINI_BASE_URL"] = "https://generativelanguage.googleapis.com/v1beta/models/gemini-1.5-flash:generateContent"; // Replace with the actual Gemini base URL
builder.Configuration["DEEPSEEK_API_KEY"] = "sk-f401716ea6b84b8ba45a965f472a4a60"; // Replace with your DeepSeek API key

// Register API explorer and Swagger services
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Register required services
builder.Services.AddTransient<IChatService, OpenAiChatService>();
builder.Services.AddTransient<OpenAiTranslationService>();
builder.Services.AddHttpClient<GoogleTranslateService>(); // GoogleTranslateService requires HttpClient
builder.Services.AddTransient<GoogleTranslateService>();
builder.Services.AddHttpClient<GeminiTranslationService>(); // GeminiTranslationService requires HttpClient
builder.Services.AddTransient<GeminiTranslationService>();
builder.Services.AddHttpClient<GeminiCategorizationService>();
builder.Services.AddTransient<GeminiCategorizationService>();

builder.Services.AddHttpClient<GeminiChatService>();
builder.Services.AddTransient<IGeminiChatService, GeminiChatService>();
//builder.Services.AddHttpClient<GeminiCategorizationService>();
//builder.Services.AddTransient<GeminiCategorizationService>();

var app = builder.Build();

// Enable Swagger middleware in development environment
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Translation endpoint using the "Model" field as the provider indicator.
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

app.MapPost("/chat", (ChatRequest req, IServiceProvider serviceProvider, ILogger<Program> logger) =>
{
    try
    {
        IChatService chatService;

        if (!string.IsNullOrEmpty(req.Model) && req.Model.StartsWith("gemini", StringComparison.OrdinalIgnoreCase))
        {
            chatService = serviceProvider.GetRequiredService<GeminiChatService>();
        }
        else if (!string.IsNullOrEmpty(req.Model) && req.Model.Equals("DeepSeek", StringComparison.OrdinalIgnoreCase))
        {
            chatService = serviceProvider.GetRequiredService<DeepSeekChatService>();
        }
        else
        {
            chatService = serviceProvider.GetRequiredService<OpenAiChatService>();
        }
	try
	{
		object chatService; 

        var response = chatService.GetCompletion(req.Prompt, req.Model);
        return Results.Json(new { response });
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Chat processing error");
        return Results.Problem("Chat error: " + ex.Message);
    }
		if (!string.IsNullOrEmpty(req.Model) && req.Model.StartsWith("gemini", StringComparison.OrdinalIgnoreCase))
		{
			chatService = serviceProvider.GetRequiredService<IGeminiChatService>();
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



// Summarization endpoint using IChatService
app.MapPost("/summarize", (SummarizeRequest req, IServiceProvider serviceProvider, ILogger<Program> logger) =>
{
	try
	{
		string prompt = $"Summarize the following text in 3-5 sentences: {req.Text}";

		// Choose the correct service based on the model
		if (!string.IsNullOrEmpty(req.Model) && req.Model.StartsWith("gemini", StringComparison.OrdinalIgnoreCase))
		{
			var chatService = serviceProvider.GetRequiredService<IGeminiChatService>();
			var reply = chatService.GetCompletion(prompt, req.Model);
			return Results.Json(new { summary = reply });
		}
		else
		{
			var chatService = serviceProvider.GetRequiredService<IChatService>();
			var reply = chatService.GetCompletion(prompt, req.Model);
			return Results.Json(new { summary = reply });
		}
	}
	catch (Exception ex)
	{
		logger.LogError(ex, "Error in summarization endpoint");
		return Results.Problem("Summarization error: " + ex.Message);
	}
});


app.MapPost("/categorize", (CategorizeRequest req, IServiceProvider serviceProvider, ILogger<Program> logger) =>
{
	try
	{
		object chatService;

		if (!string.IsNullOrEmpty(req.Model) && req.Model.StartsWith("gemini", StringComparison.OrdinalIgnoreCase))
		{
			chatService = serviceProvider.GetRequiredService<IGeminiChatService>();
		}
		else
		{
			chatService = serviceProvider.GetRequiredService<IChatService>();
		}

		string reply;

		if (chatService is IChatService openAiService)
		{
			reply = openAiService.GetCompletion(GetCategorizationPrompt(req.Text, req.Categories), req.Model);
		}
		else if (chatService is IGeminiChatService geminiService)
		{
			reply = geminiService.GetCompletion(GetCategorizationPrompt(req.Text, req.Categories), req.Model);
		}
		else
		{
			throw new InvalidOperationException("No valid chat service found.");
		}

		return Results.Json(new { categorization = reply });
	}
	catch (Exception ex)
	{
		logger.LogError(ex, "Error in categorization endpoint");
		return Results.Problem("Categorization error: " + ex.Message);
	}
});

static string GetCategorizationPrompt(string text, string[] categories)
{
	string providedCategories = string.Join(", ", categories);

	return "Evaluate the following text and the provided categories. " +
		   "For the provided categories, rate each based on its relevance to the text and return up to 3 of these categories with a percentage score indicating their relevance. " +
		   "If fewer than 3 are provided, return them all. " +
		   "Additionally, suggest 3 new categories that are relevant to the text, each with a percentage score. " +
		   "Return a JSON object with two keys: providedCategories and suggestedCategories. " +
		   "The providedCategories value should be a JSON array of objects with keys category and percentage. " +
		   "The suggestedCategories value should be a JSON array of exactly 3 objects with keys category and percentage. " +
		   "Do not include any extra text, explanations, or markdown formatting. " +
		   $"Text: '{text}'. Provided Categories: '{providedCategories}'.";
}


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
app.MapPost("/entities", (EntitiesRequest req, IServiceProvider serviceProvider, ILogger<Program> logger) =>
{
	try
	{
		object chatService;

		if (!string.IsNullOrEmpty(req.Model) && req.Model.StartsWith("gemini", StringComparison.OrdinalIgnoreCase))
		{
			chatService = serviceProvider.GetRequiredService<IGeminiChatService>();
		}
		else
		{
			chatService = serviceProvider.GetRequiredService<IChatService>();
		}

		string reply;

		if (chatService is IChatService openAiService)
		{
			reply = openAiService.GetCompletion(GetEntityExtractionPrompt(req.Text), req.Model);
		}
		else if (chatService is IGeminiChatService geminiService)
		{
			reply = geminiService.GetCompletion(GetEntityExtractionPrompt(req.Text), req.Model);
		}
		else
		{
			throw new InvalidOperationException("No valid chat service found.");
		}

		return Results.Json(new { entities = reply });
	}
	catch (Exception ex)
	{
		logger.LogError(ex, "Error in entity recognition endpoint");
		return Results.Problem("Entity recognition error: " + ex.Message);
	}
});

 static string GetEntityExtractionPrompt(string text)
{
	return "Extract key dates and document numbers from the following text. " +
		   "This includes expiration dates, issuance dates, passport numbers, identification numbers, and similar items. " +
		   "Return only a JSON array of objects, where each object has two keys: \"entity\" (the extracted value) and \"type\" (a string indicating the type, e.g. 'date', 'expiration date', 'passport number'). " +
		   "Do not include any additional text, explanations, or markdown formatting. " +
		   $"Text: {text}.";
}


if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.Run();
