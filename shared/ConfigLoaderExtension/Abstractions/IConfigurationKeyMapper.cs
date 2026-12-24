namespace ConfigLoaderExtension.Abstractions;

public interface IConfigurationKeyMapper
{
    string ToDotNetConfigurationKey(string key);
}
