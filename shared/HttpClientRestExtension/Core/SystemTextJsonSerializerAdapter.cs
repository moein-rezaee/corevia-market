using System.Text.Json;
using HttpClientRestExtension.Core.Contracts;

namespace HttpClientRestExtension.Core;

internal sealed class SystemTextJsonSerializerAdapter : IJsonSerializerAdapter
{
    private readonly JsonSerializerOptions _options;

    public SystemTextJsonSerializerAdapter(JsonSerializerOptions? options = null)
    {
        _options = options ?? new JsonSerializerOptions(JsonSerializerDefaults.Web);
    }

    public string Serialize(object instance)
        => JsonSerializer.Serialize(instance, _options);
}
