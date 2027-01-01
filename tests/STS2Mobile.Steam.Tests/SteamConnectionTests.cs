using System.Diagnostics;
using SteamKit2;
using SteamKit2.Discovery;
using SteamKit2.Internal;
using STS2Mobile.Steam.Abstractions;
using STS2Mobile.Steam.Connection;

namespace STS2Mobile.Steam.Tests;

public sealed class SteamConnectionTests
{
    [Fact]
    public async Task DisposedConnectionNeverReadsTheTokenAgain()
    {
        int tokenReads = 0;
        var connection = new SteamConnection("player_one", () => { tokenReads++; return "refresh-token"; }, new QuietLogger());

        connection.Dispose();
        connection.Dispose();

        Assert.Throws<ObjectDisposedException>(() => connection.SignIn(CancellationToken.None));
        Assert.Throws<ObjectDisposedException>(() => _ = connection.Apps);
        Assert.Throws<ObjectDisposedException>(() => _ = connection.Content);
        Assert.Throws<ObjectDisposedException>(() => _ = connection.Matchmaking);
        Assert.Throws<ObjectDisposedException>(() => _ = connection.SteamId);
        await Assert.ThrowsAsync<ObjectDisposedException>(() => connection.GetPersonaNamesAsync([76561198000000001]));
        await Assert.ThrowsAsync<ObjectDisposedException>(() => connection.SendCloudAsync<CPlayer_GetPlayerLinkDetails_Request, CPlayer_GetPlayerLinkDetails_Response>("Get", new()));
        await Assert.ThrowsAsync<ObjectDisposedException>(() => connection.SendPublishedFileAsync<CPlayer_GetPlayerLinkDetails_Request, CPlayer_GetPlayerLinkDetails_Response>("Get", new()));
        await Assert.ThrowsAsync<ObjectDisposedException>(connection.RevokeRefreshTokenAsync);
        Assert.Equal(0, tokenReads);
    }

    [Fact]
    public async Task PreCancelledTokenStopsSignInAndCloudCallBeforeReadingToken()
    {
        int tokenReads = 0;
        using var connection = new SteamConnection("player_one", () => { tokenReads++; return "refresh-token"; }, new QuietLogger());
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();

        Assert.Throws<OperationCanceledException>(() => connection.SignIn(cancelled.Token));
        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            connection.SendCloudAsync<CPlayer_GetPlayerLinkDetails_Request, CPlayer_GetPlayerLinkDetails_Response>("Get", new(), cancelled.Token));
        Assert.Equal(0, tokenReads);
    }

    [Fact]
    public void AnUnreachableSteamFailsAtOnce()
    {
        var nowhere = SteamConfiguration.Create(builder => builder.WithDirectoryFetch(false).WithServerListProvider(new NoNetwork()));
        using var connection = new SteamConnection("player_one", () => "refresh-token", new QuietLogger(), signInOnce: false, nowhere);
        var clock = Stopwatch.StartNew();
        Assert.Throws<TimeoutException>(() => connection.SignIn(CancellationToken.None));
        Assert.InRange(clock.Elapsed, TimeSpan.Zero, TimeSpan.FromSeconds(10));
    }

    private sealed class NoNetwork : IServerListProvider
    {
        public DateTime LastServerListRefresh => DateTime.MinValue;
        public Task<IEnumerable<ServerRecord>> FetchServerListAsync() => throw new HttpRequestException("No such host is known.");
        public Task UpdateServerListAsync(IEnumerable<ServerRecord> endpoints) => Task.CompletedTask;
    }

    private sealed class QuietLogger : ILogger
    {
        public void Info(string tag, string message, Exception? exception = null) { }
        public void Warn(string tag, string message, Exception? exception = null) { }
        public void Error(string tag, string message, Exception? exception = null) { }
    }
}
