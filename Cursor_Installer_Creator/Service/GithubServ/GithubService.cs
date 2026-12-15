using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;

using Cursor_Installer_Creator.Data;
using Cursor_Installer_Creator.Extensions;

using Microsoft.Extensions.Logging;

namespace Cursor_Installer_Creator.Service.GithubServ;

public sealed class GithubService(ILogger<GithubService> logger) : IGithubService
{
    private const string TagNameProperty = "tag_name";
    private const string AssetsProperty = "assets";
    private const string AssetNameProperty = "name";
    private const string AssetSizeProperty = "size";
    private const string AssetDigestProperty = "digest";
    private const string AssetDownloadUrlProperty = "browser_download_url";
    private const string Sha256DigestPrefix = "sha256:";
    private static readonly TimeSpan ApiTimeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan DownloadTimeout = TimeSpan.FromMinutes(10);
    private static readonly HttpClient _httpClient = CreateHttpClient();

    public async Task<AppRelease> GetLatestReleaseAsync(string repoOwner, string repoName, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(repoOwner);
        ArgumentException.ThrowIfNullOrEmpty(repoName);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(ApiTimeout);

        try
        {
            using var response = await _httpClient.GetAsync($"https://api.github.com/repos/{repoOwner}/{repoName}/releases/latest", timeout.Token);
            response.EnsureSuccessStatusCode();
            await using var content = await response.Content.ReadAsStreamAsync(timeout.Token);
            using var document = await JsonDocument.ParseAsync(content, cancellationToken: timeout.Token);

            var release = ParseRelease(document.RootElement);
            logger.LogInformation("Latest release of {Owner}/{Repo}: version={Version}, files={FileCount}", repoOwner, repoName, release.Version, release.Assets.Count);
            return release;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException($"GitHub didn't answer within {ApiTimeout.TotalSeconds:0} seconds.");
        }
    }

    public async Task DownloadAssetAsync(ReleaseAsset asset, string destinationPath, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(asset);
        ArgumentException.ThrowIfNullOrEmpty(destinationPath);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(DownloadTimeout);

        logger.LogInformation("Downloading {Asset}: bytes={Size}", asset.Name, asset.Size);
        try
        {
            using var response = await _httpClient.GetAsync(asset.DownloadUri, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            response.EnsureSuccessStatusCode();
            await using var download = await response.Content.ReadAsStreamAsync(timeout.Token);
            await using var file = File.Create(destinationPath);
            await download.CopyToAsync(file, timeout.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException($"The download of {asset.Name} didn't finish within {DownloadTimeout.TotalMinutes:0} minutes.");
        }

        await VerifyDownloadAsync(asset, destinationPath, cancellationToken);
    }

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue(Constants.GithubRepoName.Replace('-', '_'), Constants.AppVersion));
        return client;
    }

    private static AppRelease ParseRelease(JsonElement release)
    {
        var tag = GetRequiredString(release, TagNameProperty);
        if (!Version.TryParse(tag.TrimStart('v', 'V'), out var version))
            throw new InvalidDataException($"The latest release tag '{tag}' isn't a version number.");

        ReleaseAsset[] assets = [.. release.GetProperty(AssetsProperty).EnumerateArray().Select(ParseAsset)];
        return new AppRelease(version.ToReleaseVersion(), assets);
    }

    private static ReleaseAsset ParseAsset(JsonElement asset)
        => new(
            GetRequiredString(asset, AssetNameProperty),
            new Uri(GetRequiredString(asset, AssetDownloadUrlProperty)),
            asset.GetProperty(AssetSizeProperty).GetInt64(),
            GetSha256Digest(asset));

    private static string GetRequiredString(JsonElement element, string property)
        => element.GetProperty(property).GetString()
            ?? throw new InvalidDataException($"GitHub's release information has no '{property}' value.");

    private static string? GetSha256Digest(JsonElement asset)
        => asset.TryGetProperty(AssetDigestProperty, out var digest)
            && digest.ValueKind == JsonValueKind.String
            && digest.GetString() is { } value
            && value.StartsWith(Sha256DigestPrefix, StringComparison.OrdinalIgnoreCase)
                ? value[Sha256DigestPrefix.Length..]
                : null;

    private static async Task VerifyDownloadAsync(ReleaseAsset asset, string path, CancellationToken cancellationToken)
    {
        var size = new FileInfo(path).Length;
        if (size != asset.Size)
            throw new InvalidDataException($"The download of {asset.Name} is incomplete: {size} of {asset.Size} bytes arrived.");

        if (asset.Sha256 is null)
            return;

        await using var file = File.OpenRead(path);
        var hash = Convert.ToHexStringLower(await SHA256.HashDataAsync(file, cancellationToken));
        if (!string.Equals(hash, asset.Sha256, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException($"The download of {asset.Name} doesn't match the SHA-256 checksum GitHub lists for it.");
    }
}
