namespace MyCloudFunctionMicroservice.Models
{
    /// <summary>
    /// Request model for text translation.
    /// </summary>
    public record TranslateRequest(
        string Text,
        string TargetLanguage,
        string? Model = null
    );
}
