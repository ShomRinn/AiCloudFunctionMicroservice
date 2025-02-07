namespace MyCloudFunctionMicroservice.Models
{
    /// <summary>
    /// Represents a request for translating text.
    /// </summary>
    public record TranslateRequest(string Text, string TargetLanguage);
}
