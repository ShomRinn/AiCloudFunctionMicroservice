namespace MyCloudFunctionMicroservice.Models
{
    /// <summary>
    /// Represents a request for correcting grammar and spelling in the text.
    /// </summary>
    public record GrammarRequest(string Text, string? Model = null);
}
