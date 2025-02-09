using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace MyCloudFunctionMicroservice.Services
{
    /// <summary>
    /// Implementation of IChatService using the hypothetical Gemini Chat API.
    /// </summary>
    public class GeminiChatService : IChatService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<GeminiChatService> _logger;
        private readonly string _apiKey;
        private readonly string _baseUrl;

        public GeminiChatService(HttpClient httpClient, IConfiguration configuration, ILogger<GeminiChatService> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
            _apiKey = configuration["GEMINI_API_KEY"];
            if (string.IsNullOrWhiteSpace(_apiKey))
            {
                throw new InvalidOperationException("Gemini API key is not configured. Please set the GEMINI_API_KEY environment variable.");
            }

            _baseUrl = configuration["GEMINI_BASE_URL"] ?? "https://generativelanguage.googleapis.com/v1beta/models/gemini-1.5-flash:generateContent";
        }

        /// <summary>
        /// Gets a chat completion from the Gemini API.
        /// </summary>
        /// <param name="prompt">The prompt to send to the API.</param>
        /// <param name="model">Optional model name; if null, a default Gemini model is used.</param>
        /// <returns>The text of the completion.</returns>
        public string GetCompletion(string prompt, string? model = null)
        {
            // Create the request body. The JSON structure is hypothetical.
            var requestBody = new
            {
                model = string.IsNullOrWhiteSpace(model) ? "default-gemini-model" : model,
                prompt = prompt,
                temperature = 0.7,
                max_tokens = 256
            };

            string jsonRequest = JsonSerializer.Serialize(requestBody);
            using var content = new StringContent(jsonRequest, Encoding.UTF8, "application/json");

            // Set the API key in the request header.
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);

            // Construct the URL for Gemini chat completions.
            var url = $"{_baseUrl}chat/completions";

            try
            {
                var response = _httpClient.PostAsync(url, content).Result;
                if (!response.IsSuccessStatusCode)
                {
                    var errorContent = response.Content.ReadAsStringAsync().Result;
                    _logger.LogError("Gemini Chat API returned error {StatusCode}: {ErrorContent}", response.StatusCode, errorContent);
                    throw new Exception($"Gemini API request failed with status code {response.StatusCode}. Details: {errorContent}");
                }

                string responseContent = response.Content.ReadAsStringAsync().Result;
                using JsonDocument document = JsonDocument.Parse(responseContent);
                if (document.RootElement.TryGetProperty("choices", out JsonElement choicesElement) &&
                    choicesElement.GetArrayLength() > 0)
                {
                    var messageElement = choicesElement[0].GetProperty("message");
                    var text = messageElement.GetProperty("content").GetString();
                    return text?.Trim() ?? string.Empty;
                }
                else
                {
                    _logger.LogError("Gemini API response did not contain any choices.");
                    throw new Exception("Invalid response from Gemini API");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calling Gemini Chat API.");
                throw;
            }
        }
    }
}
