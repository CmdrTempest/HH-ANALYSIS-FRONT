using System;

namespace hh_analysis_frontend;

public sealed record AuthSession(
    Guid UserId,
    string Email,
    string AccessToken,
    DateTimeOffset ExpiresAt,
    string TokenType)
{
    public bool IsExpired(DateTimeOffset nowUtc)
        => ExpiresAt <= nowUtc;
}


