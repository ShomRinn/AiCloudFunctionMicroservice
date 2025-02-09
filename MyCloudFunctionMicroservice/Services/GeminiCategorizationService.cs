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
    /// Implementation of categorization using the Gemini (Generative Language) API.
    /// This service sends a prompt to evaluate provided categories and suggest new ones,
    /// and returns a JSON object with two keys: providedCategories and suggestedCategories.
    /// </summary>
    public class GeminiCategorizationService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<GeminiCategorizationService> _logger;
        private readonly string _apiKey;
        private readonly string _baseUrl;

        public GeminiCategorizationService(HttpClient httpClient, IConfiguration configuration, ILogger<GeminiCategorizationService> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
            _apiKey = configuration["GEMINI_API_KEY"];
            if (string.IsNullOrWhiteSpace(_apiKey))
            {
                throw new InvalidOperationException("Gemini API key is not configured. Please set the GEMINI_API_KEY environment variable.");
            }
            // Use the official Gemini endpoint for content generation.
            _baseUrl = configuration["GEMINI_BASE_URL"]
                       ?? "https://generativelanguage.googleapis.com/v1beta/models/gemini-1.5-flash:generateContent";
        }

        /// <summary>
        /// Categorizes the provided text using the Gemini API.
        /// Constructs a prompt instructing the model to evaluate provided categories and suggest new ones.
        /// The prompt does not include any quotation marks in its instructions.
        /// </summary>
        /// <param name="text">The text to categorize.</param>
        /// <param name="providedCategories">An array of provided category names.</param>
        /// <returns>The categorization result as a JSON string.</returns>
        public string Categorize(string text, string[] providedCategories)
        {
            // Convert provided categories to a comma-separated string.
            var categoriesString = string.Join(", ", providedCategories);

            // Construct the prompt without using any quotation marks inside the text.
            var prompt =
                "Evaluate the following text and the provided categories. " +
                "For the provided categories, rate each based on its relevance to the text and return up to 3 of these categories with a percentage score indicating their relevance if fewer than 3 are provided return them all. " +
                "Additionally, suggest 3 new categories that are relevant to the text each with a percentage score. " +
                "Return a JSON object with two keys: providedCategories and suggestedCategories. " +
                "The providedCategories value should be a JSON array of objects with keys category and percentage. " +
                "The suggestedCategories value should be a JSON array of exactly 3 objects with keys category and percentage. " +
                "Do not include any extra text explanations or markdown formatting. " +
                $"Text: '{text}'. Provided Categories: '{categoriesString}'.";

            // Build the request payload.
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

            // Build the full URL by appending the API key as a query parameter.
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
                    _logger.LogError("Gemini Categorization API returned error {StatusCode}: {ErrorContent}", response.StatusCode, errorContent);
                    throw new Exception($"Gemini Categorization API request failed with status code {response.StatusCode}. Details: {errorContent}");
                }

                string responseContent = response.Content.ReadAsStringAsync().Result;
                _logger.LogInformation("Gemini Categorization API response: {ResponseContent}", responseContent);

                using JsonDocument document = JsonDocument.Parse(responseContent);
                if (document.RootElement.TryGetProperty("candidates", out JsonElement candidatesElement) &&
                    candidatesElement.GetArrayLength() > 0)
                {
                    // Extract from the "content" property.
                    if (candidatesElement[0].TryGetProperty("content", out JsonElement contentElement))
                    {
                        // Expect content to be an object with a parts array.
                        if (contentElement.ValueKind == JsonValueKind.Object &&
                            contentElement.TryGetProperty("parts", out JsonElement partsElement) &&
                            partsElement.ValueKind == JsonValueKind.Array &&
                            partsElement.GetArrayLength() > 0)
                        {
                            var firstPart = partsElement[0];
                            if (firstPart.TryGetProperty("text", out JsonElement textElement))
                            {
                                string result = textElement.GetString()?.Trim() ?? string.Empty;
                                if (string.IsNullOrEmpty(result))
                                {
                                    throw new Exception("Empty categorization result.");
                                }
                                return result;
                            }
                            else
                            {
                                _logger.LogError("Gemini Categorization API response: parts array does not contain a text property.");
                                throw new Exception("Invalid response format from Gemini Categorization API: missing text in parts.");
                            }
                        }
                        else if (contentElement.ValueKind == JsonValueKind.String)
                        {
                            string result = contentElement.GetString()?.Trim() ?? string.Empty;
                            if (string.IsNullOrEmpty(result))
                                throw new Exception("Empty categorization result.");
                            return result;
                        }
                        else
                        {
                            _logger.LogError("Gemini Categorization API response content is not in the expected format.");
                            throw new Exception("Invalid response format from Gemini Categorization API: unexpected content format.");
                        }
                    }
                    else
                    {
                        _logger.LogError("Gemini Categorization API response does not contain a content key.");
                        throw new Exception("Invalid response from Gemini Categorization API: missing content key.");
                    }
                }
                else
                {
                    _logger.LogError("Gemini Categorization API response did not contain any candidates.");
                    throw new Exception("Invalid response from Gemini Categorization API: no candidates.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calling Gemini Categorization API.");
                throw;
            }
        }
    }
}