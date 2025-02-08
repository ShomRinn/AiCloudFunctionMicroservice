using Microsoft.Extensions.Logging;

namespace MyCloudFunctionMicroservice.Services
{
    /// <summary>
    /// Translation service that uses OpenAI's Chat API via the IChatService.
    /// </summary>
    public class OpenAiTranslationService : ITranslationService
    {
        private readonly IChatService _chatService;
        private readonly ILogger<OpenAiTranslationService> _logger;

        public OpenAiTranslationService(IChatService chatService, ILogger<OpenAiTranslationService> logger)
        {
            _chatService = chatService;
            _logger = logger;
        }

        public string Translate(string text, string targetLanguage)
        {
            // Construct the prompt using the text and target language.
            string prompt = $"Translate the following text to {targetLanguage}: {text}";
            return _chatService.GetCompletion(prompt);
        }
    }
}
