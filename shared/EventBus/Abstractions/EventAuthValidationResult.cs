namespace EventBus.Abstractions;

public sealed record EventAuthValidationResult(bool IsValid, string? Error = null);
