using System.Text;
using HttpClientRestExtension.Core.Contracts;

namespace HttpClientRestExtension.Core;

internal sealed class JsonContentFactory : IHttpContentFactory
{
    private readonly IJsonSerializerAdapter _serializer;

    public JsonContentFactory(IJsonSerializerAdapter serializer)
    {
        _serializer = serializer ?? throw new ArgumentNullException(nameof(serializer));
    }

    public HttpContent? CreateJson(object? instance)
    {
        if (instance is null)
        {
            return null;
        }

        var json = _serializer.Serialize(instance);
        return new StringContent(json, Encoding.UTF8, "application/json");
    }
}
