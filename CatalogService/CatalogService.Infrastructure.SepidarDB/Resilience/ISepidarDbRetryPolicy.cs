namespace CatalogService.Infrastructure.SepidarDB.Resilience;

public interface ISepidarDbRetryPolicy
{
	Task ExecuteAsync(Func<CancellationToken, Task> action, string operationName, CancellationToken cancellationToken);
	Task<T> ExecuteAsync<T>(Func<CancellationToken, Task<T>> action, string operationName, CancellationToken cancellationToken);
}
