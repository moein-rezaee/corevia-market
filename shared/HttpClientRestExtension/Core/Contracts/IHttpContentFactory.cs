namespace HttpClientRestExtension.Core.Contracts;

internal interface IHttpContentFactory
{
    HttpContent? CreateJson(object? instance);
}
