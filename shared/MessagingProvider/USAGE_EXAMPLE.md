[فارسی](./USAGE_EXAMPLE.fa.md)

# MessagingProvider Usage Example


This example demonstrates how to use the MessagingProvider extension in a microservice.

## Example Service: NotificationService

### 1. Add Reference to MessagingProvider

```bash
dotnet add NotificationService.Api reference .../shared/MessagingProvider/MessagingProvider.csproj
```

### 2. Configure Environment Variables (.env)

```env
# RabbitMQ Configuration
RABBITMQ_HOST=localhost
RABBITMQ_PORT=5672
RABBITMQ_USERNAME=guest
RABBITMQ_PASSWORD=guest
RABBITMQ_VHOST=/
```

### 3. Configure appsettings.json

```json
{
  "Messaging": {
    "DefaultProvider": "RabbitMQ"
  }
}
```

### 4. Register in Program.cs

```csharp
using MessagingExtension;
using DotNetEnv;

var builder = WebApplication.CreateBuilder(args);

// Load environment variables
Env.Load();

// Add services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Add MessagingExtension
builder.Services.AddMessagingExtension(builder.Configuration);

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
```

### 5. Use in Service Layer

```csharp
using MessagingExtension.Abstractions;
using MessagingExtension.Core;
using System.Text.Json;

namespace NotificationService.Application.Services;

public class NotificationMessageService
{
    private readonly IMessagingProvider _messagingProvider;
    private readonly ILogger<NotificationMessageService> _logger;

    public NotificationMessageService(
        IMessagingProvider messagingProvider,
        ILogger<NotificationMessageService> logger)
    {
        _messagingProvider = messagingProvider;
        _logger = logger;
    }

    public async Task<bool> PublishUserNotificationAsync(
        Guid userId,
        string title,
        string content,
        CancellationToken cancellationToken = default)
    {
        var payload = new
        {
            UserId = userId,
            Title = title,
            Content = content,
            CreatedAt = DateTime.UtcNow
        };

        var message = new MessagingMessage
        {
            Exchange = "notifications",
            RoutingKey = "user.notification",
            Body = JsonSerializer.Serialize(payload),
            Persistent = true,
            Headers = new Dictionary<string, object>
            {
                { "notification-type", "user" },
                { "priority", "normal" },
                { "timestamp", DateTimeOffset.UtcNow.ToUnixTimeSeconds() }
            }
        };

        var result = await _messagingProvider.PublishAsync(message, cancellationToken);

        if (result.Success)
        {
            _logger.LogInformation(
                "Notification published successfully for user {UserId}. MessageId: {MessageId}",
                userId,
                result.MessageId);
            return true;
        }
        else
        {
            _logger.LogError(
                "Failed to publish notification for user {UserId}. Error: {Error}",
                userId,
                result.Message);
            return false;
        }
    }

    public async Task<bool> PublishOrderEventAsync(
        Guid orderId,
        string eventType,
        object eventData,
        CancellationToken cancellationToken = default)
    {
        var message = new MessagingMessage
        {
            Exchange = "orders",
            RoutingKey = $"order.{eventType}",
            Body = JsonSerializer.Serialize(new
            {
                OrderId = orderId,
                EventType = eventType,
                EventData = eventData,
                Timestamp = DateTime.UtcNow
            }),
            Persistent = true
        };

        var result = await _messagingProvider.PublishAsync(message, cancellationToken);
        return result.Success;
    }
}
```

### 6. Use in API Controller

```csharp
using Microsoft.AspNetCore.Mvc;
using NotificationService.Application.Services;

namespace NotificationService.Api.Controllers;

[ApiController]
[Route("v1/api/[controller]")]
public class MessagesController : ControllerBase
{
    private readonly NotificationMessageService _messageService;
    private readonly ILogger<MessagesController> _logger;

    public MessagesController(
        NotificationMessageService messageService,
        ILogger<MessagesController> logger)
    {
        _messageService = messageService;
        _logger = logger;
    }

    [HttpPost("send")]
    public async Task<IActionResult> SendNotification(
        [FromBody] SendNotificationRequest request,
        CancellationToken cancellationToken)
    {
        var success = await _messageService.PublishUserNotificationAsync(
            request.UserId,
            request.Title,
            request.Content,
            cancellationToken);

        if (success)
        {
            return Ok(new { message = "Notification queued successfully" });
        }

        return StatusCode(500, new { message = "Failed to queue notification" });
    }
}

public record SendNotificationRequest(
    Guid UserId,
    string Title,
    string Content
);
```

### 7. Advanced: Using Factory for Multiple Providers

```csharp
using MessagingExtension.Abstractions;
using MessagingExtension.Core;

public class EventPublisher
{
    private readonly IMessagingProviderFactory _factory;
    private readonly ILogger<EventPublisher> _logger;

    public EventPublisher(
        IMessagingProviderFactory factory,
        ILogger<EventPublisher> logger)
    {
        _factory = factory;
        _logger = logger;
    }

    public async Task PublishToSpecificProvider(
        MessagingProviderKind provider,
        string exchange,
        string routingKey,
        object data)
    {
        // Get specific provider
        var messagingProvider = _factory.Get(provider);

        var message = new MessagingMessage
        {
            Exchange = exchange,
            RoutingKey = routingKey,
            Body = JsonSerializer.Serialize(data),
            Persistent = true
        };

        var result = await messagingProvider.PublishAsync(message);

        if (!result.Success)
        {
            _logger.LogError("Failed to publish via {Provider}: {Error}",
                provider, result.Message);
        }
    }

    public async Task PublishToAllProviders(
        string exchange,
        string routingKey,
        object data)
    {
        // Get all configured providers
        var providers = _factory.GetAll();

        var message = new MessagingMessage
        {
            Exchange = exchange,
            RoutingKey = routingKey,
            Body = JsonSerializer.Serialize(data),
            Persistent = true
        };

        foreach (var provider in providers)
        {
            await provider.PublishAsync(message);
        }
    }
}
```

### 8. Docker Compose Setup

Add RabbitMQ to your docker-compose.yml:

```yaml
version: "3.8"

services:
  rabbitmq:
    image: rabbitmq:3.13-management
    container_name: rabbitmq
    ports:
      - "5672:5672" # AMQP port
      - "15672:15672" # Management UI
    environment:
      RABBITMQ_DEFAULT_USER: guest
      RABBITMQ_DEFAULT_PASS: guest
    volumes:
      - ./data/rabbitmq:/var/lib/rabbitmq
    networks:
      - online-shop

  notification-service:
    build:
      context: .
      dockerfile: NotificationService.Api/Dockerfile
    container_name: notification-service
    ports:
      - "5260:80"
    environment:
      RABBITMQ_HOST: rabbitmq
      RABBITMQ_PORT: 5672
      RABBITMQ_USERNAME: guest
      RABBITMQ_PASSWORD: guest
    depends_on:
      - rabbitmq
    networks:
      - online-shop

networks:
  online-shop:
    external: true
```

### 9. Testing

Access RabbitMQ Management UI at: http://localhost:15672

- Username: guest
- Password: guest

You can monitor queues, exchanges, and messages through the web interface.

## Common Use Cases

### 1. Email Notifications

```csharp
var message = new MessagingMessage
{
    Exchange = "notifications",
    RoutingKey = "email.send",
    Body = JsonSerializer.Serialize(new
    {
        To = "user@example.com",
        Subject = "Welcome!",
        Body = "Welcome to our platform"
    })
};
```

### 2. Order Processing

```csharp
var message = new MessagingMessage
{
    Exchange = "orders",
    RoutingKey = "order.created",
    Body = JsonSerializer.Serialize(orderId)
};
```

### 3. Audit Logging

```csharp
var message = new MessagingMessage
{
    Exchange = "audit",
    RoutingKey = "audit.log",
    Body = JsonSerializer.Serialize(new
    {
        Action = "UserLogin",
        UserId = userId,
        Timestamp = DateTime.UtcNow
    }),
    Headers = new Dictionary<string, object>
    {
        { "severity", "info" },
        { "service", "identity-service" }
    }
};
```

## Error Handling Best Practices

```csharp
public async Task<bool> PublishWithRetry(
    MessagingMessage message,
    int maxRetries = 3)
{
    for (int i = 0; i < maxRetries; i++)
    {
        var result = await _messagingProvider.PublishAsync(message);

        if (result.Success)
        {
            return true;
        }

        _logger.LogWarning(
            "Failed to publish message (attempt {Attempt}/{MaxRetries}): {Error}",
            i + 1, maxRetries, result.Message);

        if (i < maxRetries - 1)
        {
            await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, i))); // Exponential backoff
        }
    }

    return false;
}
```
