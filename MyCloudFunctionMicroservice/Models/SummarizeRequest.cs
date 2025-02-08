namespace MyCloudFunctionMicroservice.Models
{
    /// <summary>
    /// Request model for text summarization.
    /// </summary>
    public record SummarizeRequest(string Text, string? Model = null);
}