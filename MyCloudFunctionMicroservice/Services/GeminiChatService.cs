using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System;
using System.Threading.Tasks;

namespace MyCloudFunctionMicroservice.Services
{
	public class GeminiChatService : IGeminiChatService
	{
		private readonly HttpClient _httpClient;
		private readonly ILogger<GeminiChatService> _logger;
		private readonly string _apiKey;
		private readonly string _baseUrl = "https://generativelanguage.googleapis.com/v1beta/models/gemini-1.5-flash:generateContent";

		public GeminiChatService(IConfiguration configuration, ILogger<GeminiChatService> logger, HttpClient httpClient)
		{
			_logger = logger;
			_httpClient = httpClient;
			_apiKey = configuration["GEMINI_API_KEY"];

			if (string.IsNullOrWhiteSpace(_apiKey))
			{
				throw new InvalidOperationException("Google Gemini API key is missing. Set GEMINI_API_KEY in the configuration.");
			}
		}

		public string GetCompletion(string prompt, string? model = null)
		{
			try
			{
				string modelToUse = string.IsNullOrWhiteSpace(model) ? "gemini-1.5-flash" : model;

				// Формируем запрос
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

				var url = $"{_baseUrl}?key={_apiKey}";

				// Отправляем запрос
				var response = _httpClient.PostAsync(url, content).Result;
				string jsonResponse = response.Content.ReadAsStringAsync().Result;

				// Логируем ответ
				_logger.LogInformation("Gemini API Response: {ResponseContent}", jsonResponse);

				if (!response.IsSuccessStatusCode)
				{
					_logger.LogError("Gemini API returned error {StatusCode}: {ErrorContent}", response.StatusCode, jsonResponse);
					throw new Exception($"Gemini API request failed with status {response.StatusCode}. Details: {jsonResponse}");
				}

				// Обрабатываем JSON через `JsonDocument`
				using JsonDocument document = JsonDocument.Parse(jsonResponse);

				if (document.RootElement.TryGetProperty("candidates", out JsonElement candidatesElement) &&
					candidatesElement.GetArrayLength() > 0)
				{
					if (candidatesElement[0].TryGetProperty("content", out JsonElement contentElement))
					{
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
									throw new Exception("Empty response from Gemini API.");
								}
								return result;
							}
							else
							{
								_logger.LogError("Gemini API response: parts array does not contain a text property.");
								throw new Exception("Invalid response format from Gemini API: missing text in parts.");
							}
						}
						else if (contentElement.ValueKind == JsonValueKind.String)
						{
							string result = contentElement.GetString()?.Trim() ?? string.Empty;
							if (string.IsNullOrEmpty(result))
							{
								throw new Exception("Empty response from Gemini API.");
							}
							return result;
						}
						else
						{
							_logger.LogError("Gemini API response content is not in the expected format.");
							throw new Exception("Invalid response format from Gemini API: unexpected content format.");
						}
					}
					else
					{
						_logger.LogError("Gemini API response does not contain a content key.");
						throw new Exception("Invalid response from Gemini API: missing content key.");
					}
				}
				else
				{
					_logger.LogError("Gemini API response did not contain any candidates.");
					throw new Exception("Invalid response from Gemini API: no candidates.");
				}
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Error calling Gemini API.");
				return $"An error occurred while generating text. Details: {ex.Message}";
			}
		}
	}
}
