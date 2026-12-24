namespace OrderService.Domain.Ports;

public sealed class CustomerResolutionException(string message, string code, Exception? innerException = null) : Exception(message, innerException)
{
    public string Code { get; } = code;
}
