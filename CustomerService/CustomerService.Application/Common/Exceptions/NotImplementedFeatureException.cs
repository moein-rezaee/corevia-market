using System.Net;
using ErrorHandling.Core.Exceptions;

namespace CustomerService.Application.Common.Exceptions;

public sealed class NotImplementedFeatureException : ServiceException
{
    public NotImplementedFeatureException(string message, string errorCode = "feature_not_implemented")
        : base(message, HttpStatusCode.NotImplemented, errorCode)
    {
    }
}
