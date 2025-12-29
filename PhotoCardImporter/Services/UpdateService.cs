using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace PhotoCardImporter.Services;

public sealed class UpdateService
{
    private readonly ILogger _logger;

    public UpdateService(ILogger logger)
    {
        _logger = logger;
    }

    public async Task<UpdateInfo?> CheckGitHubLatestReleaseAsync(string owner, string repo, CancellationToken cancellationToken)
    {
        try
        {
            using var http = new HttpClient();
            http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("PhotoCardImporter", GetCurrentVersionString()));

            var url = $"https://api.github.com/repos/{owner}/{repo}/releases/latest";
            var json = await http.GetStringAsync(url, cancellationToken).ConfigureAwait(false);

            var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            var tag = root.GetProperty("tag_name").GetString() ?? "";
            var version = ParseVersion(tag);
            if (version is null)
                return null;

            string? notes = null;
            if (root.TryGetProperty("body", out var body))
                notes = body.GetString();

            string? assetUrl = null;
            string? assetName = null;

            if (root.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Array)
            {
                foreach (var a in assets.EnumerateArray())
                {
                    var name = a.GetProperty("name").GetString() ?? "";
                    var browser = a.GetProperty("browser_download_url").GetString() ?? "";
                    if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    {
                        assetName = name;
                        assetUrl = browser;
                        break;
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(assetUrl))
                return null;

            return new UpdateInfo
            {
                Version = version,
                Tag = tag,
                Notes = notes ?? "",
                DownloadUrl = assetUrl,
                AssetName = assetName ?? "PhotoCardImporter-Setup.exe"
            };
        }
        catch (Exception ex)
        {
            _logger.Warn($"Update check failed: {ex.Message}");
            return null;
        }
    }

    public Version GetCurrentVersion()
    {
        var v = typeof(UpdateService).Assembly.GetName().Version;
        return v ?? new Version(0, 0, 0, 0);
    }

    public string GetCurrentVersionString() => GetCurrentVersion().ToString();

    public async Task<string> DownloadAsync(string url, string fileName, CancellationToken cancellationToken)
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "PhotoCardImporter", "Updates");
        Directory.CreateDirectory(tempDir);

        var destPath = Path.Combine(tempDir, fileName);
        try
        {
            if (File.Exists(destPath))
                File.Delete(destPath);
        }
        catch
        {
        }

        using var http = new HttpClient();
        http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("PhotoCardImporter", GetCurrentVersionString()));

        using var resp = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
        resp.EnsureSuccessStatusCode();

        await using var src = await resp.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        await using var dst = new FileStream(destPath, FileMode.Create, FileAccess.Write, FileShare.None, 1024 * 1024, useAsync: true);
        await src.CopyToAsync(dst, cancellationToken).ConfigureAwait(false);

        return destPath;
    }

    public void LaunchInstallerAndExit(string installerPath)
    {
        var psi = new ProcessStartInfo(installerPath)
        {
            UseShellExecute = true
        };
        Process.Start(psi);
    }

    private static Version? ParseVersion(string tag)
    {
        // Accept "v1.2.3" or "1.2.3" (optional 4th part).
        var t = tag.Trim();
        if (t.StartsWith('v') || t.StartsWith('V'))
            t = t[1..];

        return Version.TryParse(t, out var v) ? v : null;
    }
}

public sealed class UpdateInfo
{
    public required Version Version { get; init; }
    public required string Tag { get; init; }
    public required string Notes { get; init; }
    public required string DownloadUrl { get; init; }
    public required string AssetName { get; init; }
}

