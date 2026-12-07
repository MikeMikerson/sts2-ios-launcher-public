using System.Net;
using System.Text.RegularExpressions;

namespace STS2Mobile.Steam.Network;

/// <summary>
/// Allows Steam's own hosts over HTTPS or WSS on port 443 and nothing else, apart from
/// <see cref="IsCloudStorage"/>.
/// </summary>
public static class SteamNetworkPolicy
{
    private static readonly string[] Roots =
    [
        "steampowered.com",
        "steamcommunity.com",
        "steamcontent.com",
        "steamstatic.com",
        // Valve's connection-manager hosts. Steam's own directory (api.steampowered.com) returns
        // only names under this domain, so no sign-in, ownership check or cloud call works without it.
        "steamserver.net"
    ];

    // Steam Cloud keeps file contents with four cloud storage providers and also serves files from
    // Valve's Steam user-content CDN, giving the signed-in client a signed address for each file.
    // Examples: cdn.steamusercontent.com, cloud-3.steamusercontent.com,
    // steamusercontent-a.akamaihd.net, steamcloud-us-west3.s3.dualstack.us-west-2.amazonaws.com,
    // steamcloud-tokyo / -us-west1 / -hk .storage.googleapis.com,
    // steamcloudquincy / steamcloudlrstyo / steamugcquincy .blob.core.windows.net,
    // steamcloud-sgp / -hkg.oss-accelerate.aliyuncs.com,
    // steamcloud-man.oss-ap-southeast-6.aliyuncs.com, steamcn-sh.oss-cn-shanghai.aliyuncs.com.
    // This exception permits moving the signed-in player's own cloud saves only. It is not part of
    // IsAllowed: only two clients accept it (see CloudStorageAccess). The one made by
    // SteamHttpClient.CreateForCloudDownloads may GET from these hosts; the one made by
    // CreateForCloudUploads may only PUT or POST, and is used only after the player confirms a Send.
    // No other client reaches these hosts. For third-party storage providers, each pattern names
    // Steam Cloud's own buckets in the provider's virtual-host form; path-style addresses, which
    // could name any bucket, are refused.
    private static readonly Regex[] CloudStorageHosts =
    [
        // Valve's Steam user-content CDN (e.g., cdn.steamusercontent.com, cloud-3.steamusercontent.com,
        // cdn.akamai.steamusercontent.com)
        new(@"^(?:[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?\.)+steamusercontent\.com\z", RegexOptions.CultureInvariant),
        // Valve's Akamai CDN alias for Steam user content
        new(@"^steamusercontent-a\.akamaihd\.net\z", RegexOptions.CultureInvariant),
        // Amazon S3 (regional, dualstack, legacy hyphenated regional, or Transfer Acceleration)
        new(@"^steam(?:cloud|ugc)-[a-z0-9]+(?:-[a-z0-9]+)*\.s3(?:(?:\.dualstack)?\.[a-z]{2}(?:-[a-z]+)+-[0-9]+|-[a-z]{2}(?:-[a-z]+)+-[0-9]+|-accelerate(?:\.dualstack)?)\.amazonaws\.com\z", RegexOptions.CultureInvariant),
        // Google Cloud Storage
        new(@"^steam(?:cloud|ugc)-[a-z0-9]+(?:-[a-z0-9]+)*\.storage\.googleapis\.com\z", RegexOptions.CultureInvariant),
        // Microsoft Azure Blob Storage (account names are at most 24 lowercase letters and digits)
        new(@"^(?:steamcloud[a-z0-9]{1,14}|steamugc[a-z0-9]{1,16})\.blob\.core\.windows\.net\z", RegexOptions.CultureInvariant),
        // Alibaba Cloud OSS (regional or transfer-acceleration)
        new(@"^steam(?:cloud|cn|ugc)-[a-z0-9]+(?:-[a-z0-9]+)*\.oss-(?:accelerate(?:-overseas)?|cn-[a-z]+|[a-z]{2}(?:-[a-z]+)+-[0-9]+)\.aliyuncs\.com\z", RegexOptions.CultureInvariant)
    ];

    public static bool IsAllowedHost(string? host)
    {
        if (string.IsNullOrEmpty(host) || host.Length > 253 ||
            host.Any(c => !(char.IsAsciiLetterOrDigit(c) || c is '.' or '-')) ||
            IPAddress.TryParse(host, out _))
            return false;

        string normalized = host.ToLowerInvariant();
        if (normalized.Split('.').Any(label => label.Length is 0 or > 63 ||
            label.StartsWith('-') || label.EndsWith('-')))
            return false;

        return Roots.Any(root => normalized == root ||
            normalized.EndsWith("." + root, StringComparison.Ordinal));
    }

    public static bool IsAllowed(Uri? uri)
    {
        return uri is { IsAbsoluteUri: true } &&
            (uri.Scheme == "https" || uri.Scheme == "wss") &&
            uri.Port == 443 && string.IsNullOrEmpty(uri.UserInfo) &&
            string.IsNullOrEmpty(uri.Fragment) && IsAllowedHost(uri.IdnHost);
    }

    /// <summary>A Steam Cloud storage address, over HTTPS on port 443. See <see cref="CloudStorageHosts"/> and <see cref="CloudStorageAccess"/>.</summary>
    public static bool IsCloudStorage(Uri? uri)
    {
        return uri is { IsAbsoluteUri: true } && uri.Scheme == "https" && uri.Port == 443 &&
            string.IsNullOrEmpty(uri.UserInfo) && string.IsNullOrEmpty(uri.Fragment) && IsCloudStorageHost(uri.IdnHost);
    }

    public static bool IsCloudStorageHost(string? host)
    {
        if (string.IsNullOrEmpty(host) || host.Length > 253)
            return false;
        string normalized = host.ToLowerInvariant();
        return CloudStorageHosts.Any(pattern => pattern.IsMatch(normalized));
    }

    /// <summary>
    /// Formats scheme, host and port only for diagnostics (never path, query or signed tokens).
    /// </summary>
    public static string DescribeDestination(Uri? uri) =>
        uri is { IsAbsoluteUri: true } ? $"scheme={uri.Scheme} host={uri.IdnHost} port={uri.Port}" : "not an absolute URL";

    /// <summary>
    /// Names the destination a refusal concerns, for diagnostics; null when the destination is
    /// allowed. Scheme, host and port only: the path, query and headers of a Steam transfer URL
    /// carry signed tokens and must never reach a log. This reports a decision and changes none.
    /// </summary>
    public static string? DescribeRefusal(Uri? uri)
    {
        if (IsAllowed(uri)) return null;
        return DescribeDestination(uri);
    }

    public static void RequireAllowed(Uri? uri)
    {
        if (!IsAllowed(uri))
            throw new NetworkPolicyException(NetworkPolicyFailure.InvalidDestination, DescribeDestination(uri));
    }
}
