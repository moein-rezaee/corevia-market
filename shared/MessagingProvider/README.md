[فارسی](./README.fa.md)

# MessagingProvider Extension


#### RabbitMQ


```bash
dotnet sln add shared/MessagingProvider/MessagingProvider.csproj
```


```bash
dotnet add <YourProject> reference shared/MessagingProvider/MessagingProvider.csproj
```


```json
{
  "Messaging": {
    "DefaultProvider": "RabbitMQ"
  }
}
```


```env
# RabbitMQ Configuration
RABBITMQ_HOST=localhost
RABBITMQ_PORT=5672
RABBITMQ_USERNAME=guest
RABBITMQ_PASSWORD=guest
RABBITMQ_VHOST=/
RABBITMQ_CONNECTION_RETRY_COUNT=3
RABBITMQ_CONNECTION_TIMEOUT_SECONDS=30
```


```csharp
using MessagingExtension;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMessagingExtension(builder.Configuration);
```


```csharp
public class NotificationService
{
    private readonly IMessagingProvider _messagingProvider;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(
        IMessagingProvider messagingProvider,
        ILogger<NotificationService> logger)
    {
        _messagingProvider = messagingProvider;
        _logger = logger;
    }

    public async Task SendNotificationAsync(string userId, string content)
    {
        var message = new MessagingMessage
        {
            Exchange = "notifications",
            RoutingKey = "user.notification",
            Body = JsonSerializer.Serialize(new
            {
                UserId = userId,
                Content = content,
                Timestamp = DateTime.UtcNow
            }),
            Persistent = true,
            Headers = new Dictionary<string, object>
            {
                { "type", "notification" },
                { "priority", "high" }
            }
        };

        var result = await _messagingProvider.PublishAsync(message);

        if (result.Success)
        {
            _logger.LogInformation("Notification sent successfully. MessageId: {MessageId}", result.MessageId);
        }
        else
        {
            _logger.LogError("Failed to send notification: {Message}", result.Message);
        }
    }
}
```


```csharp
public class EventPublisher
{
    private readonly IMessagingProviderFactory _factory;

    public EventPublisher(IMessagingProviderFactory factory)
    {
        _factory = factory;
    }

    public async Task PublishEventAsync(string eventType, object data)
    {
        var rabbitMqProvider = _factory.Get(MessagingProviderKind.RabbitMQ);

        var message = new MessagingMessage
        {
            Exchange = "events",
            RoutingKey = $"event.{eventType}",
            Body = JsonSerializer.Serialize(data),
            Persistent = true
        };

        await rabbitMqProvider.PublishAsync(message);
    }
}
```


```csharp
// Core/MessagingProviderKind.cs
public enum MessagingProviderKind
{
    RabbitMQ,
}
```


```csharp
// Kafka/KafkaOptions.cs
namespace MessagingExtension.Provider.Kafka;

public class KafkaOptions
{
    public string BootstrapServers { get; set; } = "localhost:9092";
    public string? SaslUsername { get; set; }
    public string? SaslPassword { get; set; }
    // ... other Kafka settings
}
```


```csharp
// Kafka/KafkaMessagingProvider.cs
namespace MessagingExtension.Provider.Kafka;

public class KafkaMessagingProvider : IMessagingProvider
{
    // Implementation
}
```


```csharp
// DependencyInjection.cs
var kafkaServers = configuration["KAFKA_BOOTSTRAP_SERVERS"];
if (!string.IsNullOrWhiteSpace(kafkaServers))
{
    services.Configure<KafkaOptions>(opt => { /* ... */ });
    services.AddSingleton<KafkaMessagingProvider>();
}
```

---

## English

### Description

This extension provides a unified layer for sending messages through various messaging systems (such as RabbitMQ). The design is based on the **Port/Adapter** pattern, allowing new providers to be added without modifying existing code.

### Features

- Factory pattern support for provider selection
- RabbitMQ support as the first provider
- Configurable default provider
- Automatic connection and channel management for RabbitMQ
- Persistent message support
- Custom headers support
- Comprehensive logging for troubleshooting

### Available Providers

#### RabbitMQ

- AMQP-based messaging
- Exchange and routing key support
- Persistent and non-persistent messages
- Automatic reconnection management

### Installation

#### 1. Add to Solution

```bash
dotnet sln add shared/MessagingProvider/MessagingProvider.csproj
```

#### 2. Add Reference to Your Project

```bash
dotnet add <YourProject> reference shared/MessagingProvider/MessagingProvider.csproj
```

#### 3. Configuration in `appsettings.json`

```json
{
  "Messaging": {
    "DefaultProvider": "RabbitMQ"
  }
}
```

#### 4. Environment Variables in `.env`

```env
# RabbitMQ Configuration
RABBITMQ_HOST=localhost
RABBITMQ_PORT=5672
RABBITMQ_USERNAME=guest
RABBITMQ_PASSWORD=guest
RABBITMQ_VHOST=/
RABBITMQ_CONNECTION_RETRY_COUNT=3
RABBITMQ_CONNECTION_TIMEOUT_SECONDS=30
```

#### 5. Register in `Program.cs`

```csharp
using MessagingExtension;

var builder = WebApplication.CreateBuilder(args);

// Add MessagingExtension
builder.Services.AddMessagingExtension(builder.Configuration);
```

### Usage Examples

See Persian section above for detailed code examples.

### Adding New Providers

To add a new provider (e.g., Kafka):

1. Add enum value to `MessagingProviderKind`
2. Create Options class in `Kafka/` folder
3. Implement `IMessagingProvider` interface
4. Register in `DependencyInjection.cs`
5. Add environment variable keys (e.g., `KAFKA_*`)
6. Update this README

### Configuration Keys

#### Required Environment Variables (RabbitMQ)

- `RABBITMQ_HOST`: RabbitMQ server hostname
- `RABBITMQ_PORT`: RabbitMQ server port (default: 5672)

#### Optional Environment Variables (RabbitMQ)

- `RABBITMQ_USERNAME`: Authentication username
- `RABBITMQ_PASSWORD`: Authentication password
- `RABBITMQ_VHOST`: Virtual host (default: "/")
- `RABBITMQ_CONNECTION_RETRY_COUNT`: Connection retry attempts (default: 3)
- `RABBITMQ_CONNECTION_TIMEOUT_SECONDS`: Connection timeout (default: 30)

#### appsettings.json

- `Messaging:DefaultProvider`: Default provider name (e.g., "RabbitMQ")

### Architecture

```
MessagingProvider/
├── Abstractions/
│   ├── IMessagingProvider.cs          # Main provider interface
│   └── IMessagingProviderFactory.cs   # Factory interface
├── Core/
│   ├── DefaultMessagingProvider.cs    # Default provider implementation
│   ├── MessagingProviderFactory.cs    # Factory implementation
│   ├── MessagingProviderKind.cs       # Provider enum
│   ├── MessagingResult.cs             # Result wrapper
│   ├── MessagingMessage.cs            # Message model
│   └── Options/
│       └── DefaultProviderOptions.cs  # Configuration options
├── RabbitMQ/
│   ├── RabbitMqMessagingProvider.cs   # RabbitMQ implementation
│   └── RabbitMqOptions.cs             # RabbitMQ configuration
└── DependencyInjection.cs             # Service registration
```

### Error Handling

All providers return a `MessagingResult` object:

- `Success`: Indicates if the operation succeeded
- `Message`: Error or success message
- `MessageId`: Unique identifier for the published message (if successful)

### Logging

The extension logs at the following levels:

- **Debug**: Provider selection, connection creation
- **Information**: Successful message publishing
- **Error**: Publishing failures, connection issues

### Thread Safety

- RabbitMQ provider uses connection pooling and thread-safe channel management
- Factory is registered as scoped to ensure proper lifecycle management

### Best Practices

1. **Always check the result**: Verify `result.Success` before proceeding
2. **Use persistent messages**: Set `Persistent = true` for critical messages
3. **Add correlation IDs**: Use headers for tracking and correlation
4. **Handle failures**: Implement retry logic for transient failures
5. **Monitor logs**: Track message publishing patterns and failures

### Troubleshooting

#### Connection Issues

- Verify `RABBITMQ_HOST` and `RABBITMQ_PORT` are correct
- Check network connectivity to RabbitMQ server
- Verify credentials if authentication is enabled

#### Message Not Delivered

- Ensure exchange exists on RabbitMQ server
- Verify routing key matches queue bindings
- Check RabbitMQ server logs for details

### Dependencies

- Microsoft.Extensions.Configuration.Abstractions (9.0.0)
- Microsoft.Extensions.DependencyInjection.Abstractions (9.0.0)
- Microsoft.Extensions.Logging.Abstractions (9.0.0)
- Microsoft.Extensions.Options (9.0.0)
- RabbitMQ.Client (6.8.1)

### License

See main repository LICENSE file.
## Purpose
This document exists to provide actionable, up-to-date guidance for this component.

## Scope
This document covers operational usage, maintenance expectations, and integration boundaries.

## Prerequisites
- Required runtime dependencies are installed.
- Required environment values are configured.
- Required access permissions are available.

## Configuration
- Keep runtime-sensitive values in real/main environment files.
- Keep version values synchronized between project version source and main environment.

## Run / Usage
- Follow the commands and workflows already documented in this file.
- Use repository scripts where available.

## Validation / Verification
- Validate behavior with existing test/health-check commands.
- Validate docs quality with: `scripts/docs/audit.sh`.

## Troubleshooting
- Check service logs and recent config/version changes.
- Re-verify main environment values before rollback decisions.

## Change Log
- 2026-02-17: Standard sections normalized by documentation governance automation.

## Ownership
- Owner: Platform Engineering
