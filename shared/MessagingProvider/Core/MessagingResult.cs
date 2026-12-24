namespace MessagingExtension.Core;

public class MessagingResult
{
	public bool Success { get; set; }
	public string? Message { get; set; }
	public string? MessageId { get; set; }

	public static MessagingResult Ok(string? messageId = null, string? message = null) => new()
	{
		Success = true,
		MessageId = messageId,
		Message = message ?? "Message published successfully"
	};

	public static MessagingResult Fail(string message) => new()
	{
		Success = false,
		Message = message
	};
}
