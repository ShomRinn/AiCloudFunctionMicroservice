namespace MyCloudFunctionMicroservice.Models
{
    /// <summary>
    /// Request model for text categorization that includes the text, existing categories, and an optional model.
    /// </summary>
    public record CategorizeRequest(string Text, string[] Categories, string? Model = null);
}