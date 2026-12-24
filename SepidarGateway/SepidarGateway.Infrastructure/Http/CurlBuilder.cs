using System.Net.Http;
using System.Text;

namespace SepidarGateway.Infrastructure.Http;

public interface ICurlBuilder
{
    string Build(string url, IDictionary<string, string> headers, string? body, HttpMethod method);
}

public sealed class CurlBuilder : ICurlBuilder
{
    public string Build(string url, IDictionary<string, string> headers, string? body, HttpMethod method)
    {
        var sb = new StringBuilder();
        sb.Append("curl");
        sb.Append(" -X ").Append(method.Method.ToUpperInvariant());
        sb.Append(" \"").Append(url).Append('"');

        foreach (var header in headers)
        {
            sb.Append(" -H ");
            sb.Append('"').Append(header.Key).Append(": ").Append(header.Value).Append('"');
        }

        if (!string.IsNullOrWhiteSpace(body))
        {
            sb.Append(" -d ");
            sb.Append('\'').Append(body.Replace("'", "\\'")).Append('\'');
        }

        return sb.ToString();
    }
}

