namespace HttpClientRestExtension.Abstractions;

public interface IHttpRestClientFactory
{
    IHttpRestClient GetDefault();
    IHttpRestClient Get(string provider);
    IReadOnlyCollection<string> GetAllProviders();
}
