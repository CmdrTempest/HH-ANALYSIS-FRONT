using System;
using System.Net;

namespace hh_analysis_frontend;

public sealed class ApiAuthException : Exception
{
    public HttpStatusCode StatusCode { get; }

    public ApiAuthException(HttpStatusCode statusCode, string? message = null, Exception? innerException = null)
        : base(message ?? $"API authorization failed ({(int)statusCode} {statusCode})", innerException)
    {
        StatusCode = statusCode;
    }
}


