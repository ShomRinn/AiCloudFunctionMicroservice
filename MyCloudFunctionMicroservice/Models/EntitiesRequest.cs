namespace MyCloudFunctionMicroservice.Models
{
    /// <summary>
    /// Represents a request for extracting key entities from the text.
    /// </summary>
    public record EntitiesRequest(string Text, string? Model = null);
}