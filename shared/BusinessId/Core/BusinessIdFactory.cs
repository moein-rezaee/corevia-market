using BusinessIdExtension.Abstractions;

namespace BusinessIdExtension.Core;

public sealed class BusinessIdFactory : IBusinessIdFactory
{
    public IBusinessIdEncoder Create(string providerName)
        => new BusinessIdEncoder(providerName);
}

