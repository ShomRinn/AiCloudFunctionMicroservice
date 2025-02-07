using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OpenAI.Chat;
using System;

namespace MyCloudFunctionMicroservice.Services
{
    /// <summary>
    /// Wraps the OpenAI.Chat library to obtain completions using a ChatClient.
    /// </summary>
    public class OpenAiChatService
    {
        private readonly string _apiKey;
        private readonly string _model;
        private readonly ILogger<OpenAiChatService> _logger;

        public OpenAiChatService(IConfiguration configuration, ILogger<OpenAiChatService> logger)
        {
            _logger = logger;
            _apiKey = configuration["OPENAI_API_KEY"];
            if (string.IsNullOrWhiteSpace(_apiKey))
            {
                throw new InvalidOperationException("The OpenAI API key is not configured. Please set the OPENAI_API_KEY environment variable.");
            }

            // Optionally read the model name from configuration; default to "gpt-4o-mini".
            _model = configuration["OPENAI_MODEL"] ?? "gpt-4o-mini";
        }

        /// <summary>
        /// Uses ChatClient to get a response based on the provided prompt.
        /// </summary>
        /// <param name="prompt">The prompt to send.</param>
        /// <returns>The text content of the first response message.</returns>
        public string GetCompletion(string prompt)
        {
            try
            {
                ChatClient client = new ChatClient(model: _model, apiKey: _apiKey);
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
