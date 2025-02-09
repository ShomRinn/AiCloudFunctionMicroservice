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
    /// Implementation of ITranslationService using the Gemini (Generative Language) API.
    /// </summary>
    public class GeminiTranslationService : ITranslationService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<GeminiTranslationService> _logger;
        private readonly string _apiKey;
        private readonly string _baseUrl;

        public GeminiTranslationService(HttpClient httpClient, IConfiguration configuration, ILogger<GeminiTranslationService> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
            _apiKey = configuration["GEMINI_API_KEY"];
            if (string.IsNullOrWhiteSpace(_apiKey))
            {
                throw new InvalidOperationException("Gemini API key is not configured. Please set the GEMINI_API_KEY environment variable.");
            }
            // Use the official Gemini endpoint for content generation.
            _baseUrl = configuration["GEMINI_BASE_URL"] ?? "https://generativelanguage.googleapis.com/v1beta/models/gemini-1.5-flash:generateContent";
        }

        /// <summary>
        /// Translates the given text to the target language using the Gemini API.
        /// This method constructs a translation prompt and calls the generateContent endpoint,
        /// then parses the response to extract the translated text.
        /// </summary>
        /// <param name="text">The text to translate.</param>
        /// <param name="targetLanguage">The target language code (e.g., "de" for German).</param>
        /// <returns>The translated text.</returns>
        public string Translate(string text, string targetLanguage)
        {
            // Construct the prompt to mimic the working curl command.
            // For example: "Translate 'Hello, how are you?' to target language 'de' Give only translated text, no comments"
            var prompt = $"Translate '{text}' to target language '{targetLanguage}' Give only translated text, no comments";

            // Build the request payload as required by the API.
            var requestBody = new
            {
                contents = new[]
                {
                    new
                    {
                        parts = new[]
                        {
                            new { text = prompt }
                        }
                    }
                }
            };

            string jsonRequest = JsonSerializer.Serialize(requestBody);
            using var content = new StringContent(jsonRequest, Encoding.UTF8, "application/json");

            // Build the full URL with the API key as a query parameter.
            var url = $"{_baseUrl}?key={_apiKey}";

            try
            {
                // Ensure the HTTP client accepts JSON.
                _httpClient.DefaultRequestHeaders.Accept.Clear();
                _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var response = _httpClient.PostAsync(url, content).Result;
                if (!response.IsSuccessStatusCode)
                {
                    var errorContent = response.Content.ReadAsStringAsync().Result;
                    _logger.LogError("Gemini Translation API returned error {StatusCode}: {ErrorContent}", response.StatusCode, errorContent);
                    throw new Exception($"Gemini Translation API request failed with status code {response.StatusCode}. Details: {errorContent}");
                }

                string responseContent = response.Content.ReadAsStringAsync().Result;
                _logger.LogInformation("Gemini Translation API response: {ResponseContent}", responseContent);

                using JsonDocument document = JsonDocument.Parse(responseContent);
                if (document.RootElement.TryGetProperty("candidates", out JsonElement candidatesElement) &&
                    candidatesElement.GetArrayLength() > 0)
                {
                    // Look for the "content" property in the first candidate.
                    if (candidatesElement[0].TryGetProperty("content", out JsonElement contentElement))
                    {
                        // Expecting content to be an object with a "parts" array.
                        if (contentElement.ValueKind == JsonValueKind.Object &&
                            contentElement.TryGetProperty("parts", out JsonElement partsElement) &&
                            partsElement.ValueKind == JsonValueKind.Array &&
                            partsElement.GetArrayLength() > 0)
                        {
                            var firstPart = partsElement[0];
                            if (firstPart.TryGetProperty("text", out JsonElement textElement))
                            {
                                string result = textElement.GetString()?.Trim() ?? string.Empty;
                                if (string.IsNullOrEmpty(result) || result.Equals("model", StringComparison.OrdinalIgnoreCase))
                                {
                                    throw new Exception("Invalid translation received: 'model'");
                                }
                                return result;
                            }
                            else
                            {
                                _logger.LogError("Gemini Translation API response: 'parts' array does not contain a 'text' property.");
                                throw new Exception("Invalid response format from Gemini Translation API: missing 'text' in parts.");
                            }
                        }
                        else
                        {
                            _logger.LogError("Gemini Translation API response 'content' is not in the expected format (missing 'parts' array).");
                            throw new Exception("Invalid response format from Gemini Translation API: missing 'parts' array.");
                        }
                    }
                    else
                    {
                        _logger.LogError("Gemini Translation API response does not contain a 'content' property.");
                        throw new Exception("Invalid response from Gemini Translation API: missing 'content' key.");
                    }
                }
                else
                {
                    _logger.LogError("Gemini Translation API response did not contain any candidates.");
                    throw new Exception("Invalid response from Gemini Translation API: no candidates.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calling Gemini Translation API.");
                throw;
            }
        }
    }
}
