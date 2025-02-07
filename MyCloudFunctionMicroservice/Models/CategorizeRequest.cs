namespace MyCloudFunctionMicroservice.Models
{
    /// <summary>
    /// Request model for text categorization that includes the text and existing categories.
    /// </summary>
    public record CategorizeRequest(string Text, string[] Categories);
}
