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
    /// Implementation of IChatService using the DeepSeek Chat API.
    /// </summary>
    public class DeepSeekChatService : IChatService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<DeepSeekChatService> _logger;
        private readonly string _apiKey;

        public DeepSeekChatService(HttpClient httpClient, IConfiguration configuration, ILogger<DeepSeekChatService> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
            _apiKey = configuration["DEEPSEEK_API_KEY"] ?? throw new InvalidOperationException("DeepSeek API key is not configured.");
        }

        public string GetCompletion(string prompt, string? model = null)
        {
            var requestBody = new
            {
                model = model ?? "deepseek-chat",
                messages = new[]
                {
                    new { role = "system", content = "You are a helpful assistant." },
                    new { role = "user", content = prompt }
                },
                stream = false
            };

            string jsonRequest = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(jsonRequest, Encoding.UTF8, "application/json");

            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);

            try
            {
                var response = _httpClient.PostAsync("https://api.deepseek.com/chat/completions", content).Result;
                if (!response.IsSuccessStatusCode)
                {
                    string errorContent = response.Content.ReadAsStringAsync().Result;
                    _logger.LogError("DeepSeek Chat API returned error {StatusCode}: {ErrorContent}", response.StatusCode, errorContent);
                    throw new Exception($"DeepSeek API request failed with status code {response.StatusCode}. Details: {errorContent}");
                }

                string responseContent = response.Content.ReadAsStringAsync().Result;
                using JsonDocument document = JsonDocument.Parse(responseContent);
                if (document.RootElement.TryGetProperty("choices", out JsonElement choicesElement) &&
                    choicesElement.GetArrayLength() > 0)
                {
                    var messageElement = choicesElement[0].GetProperty("message");
                    return messageElement.GetProperty("content").GetString()?.Trim() ?? string.Empty;
                }
                else
                {
                    _logger.LogError("DeepSeek Chat API response did not contain any choices.");
                    throw new Exception("Invalid response from DeepSeek Chat API.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calling DeepSeek Chat API.");
                throw;
            }
        }
    }
}
