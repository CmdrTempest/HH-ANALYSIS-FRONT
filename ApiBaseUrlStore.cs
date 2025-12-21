using System;
using System.IO;
using System.Text.Json;

namespace hh_analysis_frontend;

public static class ApiBaseUrlStore
{
    public const string DefaultBaseUrl = "http://localhost:5110/";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    private sealed record SettingsFile(string? ApiBaseUrl);

    public static string Load()
    {
        try
        {
            var path = GetSettingsPath();
            if (!File.Exists(path))
            {
                return DefaultBaseUrl;
            }

            var json = File.ReadAllText(path);
            var settings = JsonSerializer.Deserialize<SettingsFile>(json, JsonOptions);
            var candidate = settings?.ApiBaseUrl;

            return TryNormalize(candidate ?? string.Empty, out var normalized, out _)
                ? normalized
                : DefaultBaseUrl;
        }
        catch
        {
            return DefaultBaseUrl;
        }
    }

    public static bool Save(string baseUrl, out string? error)
    {
        error = null;

        if (!TryNormalize(baseUrl, out var normalized, out error))
        {
            return false;
        }

        try
        {
            var path = GetSettingsPath();
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);

            var settings = new SettingsFile(normalized);
            var json = JsonSerializer.Serialize(settings, JsonOptions);
            File.WriteAllText(path, json);

            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    public static bool TryNormalize(string input, out string normalized, out string? error)
    {
        error = null;
        normalized = DefaultBaseUrl;

        var value = (input ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(value))
        {
            normalized = DefaultBaseUrl;
            return true;
        }

        if (!value.Contains("://", StringComparison.Ordinal))
        {
            value = "http://" + value;
        }

        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri))
        {
            error = "Invalid URL";
            return false;
        }

        if (!string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            error = "Only http/https URLs are supported";
            return false;
        }

        var baseUri = new Uri(uri.GetLeftPart(UriPartial.Authority) + "/");
        normalized = baseUri.ToString();
        return true;
    }

    private static string GetSettingsPath()
    {
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "hh-analysis-frontend");
        return Path.Combine(dir, "settings.json");
    }
}


