using System;
using System.IO;
using System.Text.Json;

namespace hh_analysis_frontend;

public static class AuthSessionStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    public static AuthSession? Load()
    {
        try
        {
            var path = GetAuthPath();
            if (!File.Exists(path))
            {
                return null;
            }

            var json = File.ReadAllText(path);
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            var session = JsonSerializer.Deserialize<AuthSession>(json, JsonOptions);
            if (session == null)
            {
                return null;
            }

            if (session.IsExpired(DateTimeOffset.UtcNow))
            {
                Clear();
                return null;
            }

            return session;
        }
        catch
        {
            return null;
        }
    }

    public static bool Save(AuthSession session, out string? error)
    {
        error = null;

        if (session.IsExpired(DateTimeOffset.UtcNow))
        {
            error = "Token is expired";
            return false;
        }

        try
        {
            var path = GetAuthPath();
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);

            var json = JsonSerializer.Serialize(session, JsonOptions);
            File.WriteAllText(path, json);
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    public static void Clear()
    {
        try
        {
            var path = GetAuthPath();
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // ignore
        }
    }

    private static string GetAuthPath()
    {
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "hh-analysis-frontend");
        return Path.Combine(dir, "auth.json");
    }
}


