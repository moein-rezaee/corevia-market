namespace HttpClientRestExtension.Abstractions;

public interface IHttpRestClientProvider
{
    string Name { get; }
    IHttpRestClient CreateClient();
}
