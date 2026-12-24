namespace BusinessIdExtension.Abstractions;

public interface IBusinessIdFactory
{
    IBusinessIdEncoder Create(string providerName);
}

