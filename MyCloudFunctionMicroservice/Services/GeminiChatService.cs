using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace MyCloudFunctionMicroservice.Services
{
	/// <summary>
	/// Implementation of IChatService using Google Gemini API.
	/// </summary>
	public class GeminiChatService : IChatService
	{
		private readonly string _apiKey;
		private readonly HttpClient _httpClient;
		private readonly ILogger<GeminiChatService> _logger;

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
				var request = new
				{
					model = model ?? "gemini-2.0-flash-thinking-exp-01-21",
					prompt = prompt
				};

				var requestJson = JsonSerializer.Serialize(request);
				var content = new StringContent(requestJson, System.Text.Encoding.UTF8, "application/json");

				var response = _httpClient.PostAsync($"https://generativelanguage.googleapis.com/v1beta/models/gemini-pro:generateText?key={_apiKey}", content).Result;
				response.EnsureSuccessStatusCode();

				var jsonResponse = response.Content.ReadAsStringAsync().Result;
				var parsedResponse = JsonSerializer.Deserialize<GeminiResponse>(jsonResponse);

				return parsedResponse?.Candidates?[0]?.Content ?? "Error processing Gemini response.";
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Error calling Google Gemini API.");
				return "An error occurred while generating text.";
			}
		}

		private class GeminiResponse
		{
			public Candidate[] Candidates { get; set; }
		}

		private class Candidate
		{
			public string Content { get; set; }
		}
	}
}
