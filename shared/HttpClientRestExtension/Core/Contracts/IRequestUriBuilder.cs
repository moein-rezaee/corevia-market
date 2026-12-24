namespace HttpClientRestExtension.Core.Contracts;

internal interface IRequestUriBuilder
{
    Uri Build(string path, IDictionary<string, string?>? query);
}
