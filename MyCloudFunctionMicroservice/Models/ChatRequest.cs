namespace MyCloudFunctionMicroservice.Models
{
	/// <summary>
	/// Request model for chat-based text generation.
	/// </summary>
	public record ChatRequest(string Prompt, string? Model = null);
}
