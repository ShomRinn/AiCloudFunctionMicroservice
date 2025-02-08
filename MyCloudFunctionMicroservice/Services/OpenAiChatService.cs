using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OpenAI.Chat;
using System;

namespace MyCloudFunctionMicroservice.Services
{
    /// <summary>
    /// Implementation of IChatService using the OpenAI.Chat library.
    /// </summary>
    public class OpenAiChatService : IChatService
    {
        private readonly string _apiKey;
        private readonly string _defaultModel;
        private readonly ILogger<OpenAiChatService> _logger;

        public OpenAiChatService(IConfiguration configuration, ILogger<OpenAiChatService> logger)
        {
            _logger = logger;
            _apiKey = configuration["OPENAI_API_KEY"];
            if (string.IsNullOrWhiteSpace(_apiKey))
            {
                throw new InvalidOperationException("The OpenAI API key is not configured. Please set the OPENAI_API_KEY environment variable.");
            }

            // Use the model from configuration, or default to "gpt-4o-mini".
            _defaultModel = configuration["OPENAI_MODEL"] ?? "gpt-4o-mini";
        }

        public string GetCompletion(string prompt, string? model = null)
        {
            // If a model is provided in the request, use it; otherwise, use the default.
            string modelToUse = string.IsNullOrWhiteSpace(model) ? _defaultModel : model;
            try
            {
                ChatClient client = new ChatClient(model: modelToUse, apiKey: _apiKey);
                ChatCompletion completion = client.CompleteChat(prompt);
                return completion.Content[0].Text;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calling OpenAI Chat API.");
                throw;
            }
        }
    }
}

