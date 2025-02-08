namespace MyCloudFunctionMicroservice.Services
{
    /// <summary>
    /// Abstraction for translation services.
    /// </summary>
    public interface ITranslationService
    {
        /// <summary>
        /// Translates the provided text into the target language.
        /// </summary>
        /// <param name="text">Text to translate.</param>
        /// <param name="targetLanguage">Target language code.</param>
        /// <returns>Translated text.</returns>
        string Translate(string text, string targetLanguage);
    }
}