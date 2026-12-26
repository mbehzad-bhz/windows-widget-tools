using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;

namespace WorldClock;

public sealed record Release(Version Version, Uri Download, string Sha256);

/// <summary>Finds and downloads new versions from the project's GitHub releases.</summary>
public sealed class Updater
{
    private const string LatestRelease =
        "https://api.github.com/repos/mbehzad-bhz/windows-widget-tools/releases/latest";
    private const string DownloadFolder =
        "https://github.com/mbehzad-bhz/windows-widget-tools/releases/download/";
    private const string SetupName = "WorldClockSetup.exe";

    private readonly HttpClient _http;

    public Updater(HttpClient http, Version current)
    {
        _http = http;
        Current = ThreePart(current);
        // GitHub refuses requests without a user agent.
        _http.DefaultRequestHeaders.UserAgent.ParseAdd($"WorldClock/{Current}");
    }

    public Version Current { get; }

    /// <summary>The latest release when it is newer than this version, otherwise null.</summary>
    public async Task<Release?> FindAsync(CancellationToken cancel = default)
    {
        using var response = await _http.GetAsync(LatestRelease, cancel);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null; // Nothing has been released yet.
        response.EnsureSuccessStatusCode();

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancel));
        if (!Version.TryParse(Text(json.RootElement, "tag_name")?.TrimStart('v'), out var version)
            || ThreePart(version) <= Current
            || !json.RootElement.TryGetProperty("assets", out var assets))
            return null;

        foreach (var asset in assets.EnumerateArray())
        {
            if (Text(asset, "name") == SetupName
                && Text(asset, "browser_download_url") is { } url
                && url.StartsWith(DownloadFolder, StringComparison.Ordinal)
                && Text(asset, "digest") is { } digest
                && digest.StartsWith("sha256:", StringComparison.Ordinal))
                return new Release(ThreePart(version), new Uri(url), digest["sha256:".Length..]);
        }
        return null;
    }

    /// <summary>Downloads the installer and returns its path once its checksum matches the release.</summary>
    public async Task<string> DownloadAsync(
        Release release, IProgress<double>? progress = null, CancellationToken cancel = default)
    {
        var folder = Directory.CreateTempSubdirectory("WorldClockUpdate").FullName;
        var path = Path.Combine(folder, SetupName);
        try
        {
            using var response = await _http.GetAsync(
                release.Download, HttpCompletionOption.ResponseHeadersRead, cancel);
            response.EnsureSuccessStatusCode();

            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            await using (var source = await response.Content.ReadAsStreamAsync(cancel))
            await using (var target = File.Create(path))
            {
                var buffer = new byte[128 * 1024];
                long received = 0;
                int count;
                while ((count = await source.ReadAsync(buffer, cancel)) > 0)
                {
                    await target.WriteAsync(buffer.AsMemory(0, count), cancel);
                    hash.AppendData(buffer, 0, count);
                    received += count;
                    if (response.Content.Headers.ContentLength is > 0 and var total)
                        progress?.Report((double)received / total);
                }
            }

            if (!Convert.ToHexString(hash.GetHashAndReset()).Equals(release.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("The downloaded installer does not match the release.");
            return path;
        }
        catch
        {
            Directory.Delete(folder, true);
            throw;
        }
    }

    private static string? Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    // 1.2 and 1.2.0.0 are the same release, but Version does not treat them as equal.
    private static Version ThreePart(Version v) => new(v.Major, v.Minor, Math.Max(v.Build, 0));
}
