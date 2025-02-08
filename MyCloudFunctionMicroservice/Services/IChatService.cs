namespace MyCloudFunctionMicroservice.Services
{
    /// <summary>
    /// Provides an abstraction for chat-based text processing.
    /// </summary>
    public interface IChatService
    {
        /// <summary>
        /// Returns the completion text for the given prompt.
        /// </summary>
        /// <param name="prompt">The prompt to process.</param>
        /// <param name="model">Optional model to use (overrides the default if provided).</param>
        /// <returns>A string with the result from the chat model.</returns>
        string GetCompletion(string prompt, string? model = null);
    }
}