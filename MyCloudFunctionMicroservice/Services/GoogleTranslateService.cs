using Google.Cloud.Translate.V3;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System;

namespace MyCloudFunctionMicroservice.Services
{
    /// <summary>
    /// Translation service that uses the Google Cloud Translation API.
    /// </summary>
    public class GoogleTranslateService : ITranslationService
    {
        private readonly ILogger<GoogleTranslateService> _logger;
        private readonly string _googleApiKey;
        private readonly string _projectId;

        public GoogleTranslateService(IConfiguration configuration, ILogger<GoogleTranslateService> logger)
        {
            _logger = logger;
            _googleApiKey = configuration["GOOGLE_TRANSLATE_API_KEY"];
            _projectId = configuration["GOOGLE_PROJECT_ID"];

            if (string.IsNullOrWhiteSpace(_googleApiKey))
            {
                throw new InvalidOperationException("The Google Translate API key is not configured. Please set the GOOGLE_TRANSLATE_API_KEY environment variable.");
            }
            if (string.IsNullOrWhiteSpace(_projectId))
            {
                throw new InvalidOperationException("The Google Project ID is not configured. Please set the GOOGLE_PROJECT_ID environment variable.");
            }
        }

        public string Translate(string text, string targetLanguage)
        {
            try
            {
                // Create the TranslationServiceClient.
                TranslationServiceClient client = TranslationServiceClient.Create();

                // Configure the translation request.
                var translateRequest = new TranslateTextRequest
                {
                    Parent = "projects/ai-microservice-443307",
                    Contents = { text },
                    TargetLanguageCode = targetLanguage
                };

                // Execute the request.
                var response = client.TranslateText(translateRequest);

                // Return the translated text.
                return response.Translations[0].TranslatedText;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calling Google Translate API.");
                throw;
            }
        }
    }
}
