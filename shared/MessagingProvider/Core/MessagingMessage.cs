using System.Collections.Generic;

namespace MessagingExtension.Core;

public class MessagingMessage
{
	public string? MessageId { get; set; }
	public string Exchange { get; set; } = string.Empty;
	public string RoutingKey { get; set; } = string.Empty;
	public string Body { get; set; } = string.Empty;
	public Dictionary<string, object>? Headers { get; set; }
	public bool Persistent { get; set; } = true;
}
