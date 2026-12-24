namespace SepidarExtension.Interfaces;

public interface IIntegrationIdExtractor
{
    int Extract(string serial, int digitCount);
}

