namespace HttpClientRestExtension.Core.Contracts;

internal interface IJsonSerializerAdapter
{
    string Serialize(object instance);
}
