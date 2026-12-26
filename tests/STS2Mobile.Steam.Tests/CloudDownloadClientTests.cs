using System.Net;
using STS2Mobile.Steam.Network;
using STS2Mobile.Tests;

namespace STS2Mobile.Steam.Tests;

// Only the cloud save download client reaches Steam Cloud storage, only with GET, and every other
// protection of the Steam client still applies to it.
public sealed class CloudDownloadClientTests : IDisposable
{
    private const string CloudFile = "https://steamcloud-us-west3.s3.dualstack.us-west-2.amazonaws.com/2868840/abc?X-Amz-Signature=secret";
    private readonly RecordingTransport _transport = new();
    private readonly HttpClient _client;

    public CloudDownloadClientTests() =>
        _client = new HttpClient(new SteamOnlyHandler(_transport, CloudStorageAccess.Download));

    public void Dispose() => _client.Dispose();

    [Theory]
    [InlineData(CloudFile)]
    [InlineData("https://cdn.steamusercontent.com/ugc/12345/abc?sig=secret")]
    public async Task OrdinarySteamClientRefusesCloudStorage(string address)
    {
        var transport = new RecordingTransport();
        using var client = new HttpClient(new SteamOnlyHandler(transport));
        await Assert.ThrowsAsync<NetworkPolicyException>(() => client.GetAsync(address));
        Assert.Equal(0, transport.Calls);
    }

    [Theory]
    [InlineData(CloudFile)]
    [InlineData("https://cdn.steamusercontent.com/ugc/12345/abc?sig=secret")]
    [InlineData("https://steamusercontent-a.akamaihd.net/ugc/12345/abc")]
    [InlineData("https://steamcloud-sgp.oss-accelerate.aliyuncs.com/2868840/abc?OSSAccessKeyId=key&Signature=secret")]
    [InlineData("https://steamcloud-man.oss-ap-southeast-6.aliyuncs.com/2868840/abc?OSSAccessKeyId=key&Signature=secret")]
    [InlineData("https://steamcn-sh.oss-cn-shanghai.aliyuncs.com/2868840/abc")]
    public async Task ReachesCloudStorage(string address)
    {
        using var response = await _client.GetAsync(address);
        Assert.Equal(1, _transport.Calls);
    }

    [Fact]
    public async Task StillReachesSteam()
    {
        using var response = await _client.GetAsync("https://api.steampowered.com/");
        Assert.Equal(1, _transport.Calls);
    }

    [Theory]
    [InlineData("PUT")]
    [InlineData("POST")]
    [InlineData("DELETE")]
    public async Task CannotWriteToCloudStorage(string method)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), CloudFile);
        await Assert.ThrowsAsync<NetworkPolicyException>(() => _client.SendAsync(request));
        Assert.Equal(0, _transport.Calls);
    }

    [Theory]
    [InlineData("https://attacker.s3.dualstack.us-west-2.amazonaws.com/a")]
    [InlineData("https://attacker.oss-accelerate.aliyuncs.com/a")]
    [InlineData("https://oss-accelerate.aliyuncs.com/steamcloud-sgp/a")]
    [InlineData("https://steamusercontent.com.attacker.test/a")]
    [InlineData("https://attacker.akamaihd.net/a")]
    public async Task RefusesOtherStorageHosts(string address)
    {
        await Assert.ThrowsAsync<NetworkPolicyException>(() => _client.GetAsync(address));
        Assert.Equal(0, _transport.Calls);
    }

    [Fact]
    public async Task HostHeaderOverrideIsRefused()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, CloudFile);
        request.Headers.Host = "attacker.test";
        await Assert.ThrowsAsync<NetworkPolicyException>(() => _client.SendAsync(request));
        Assert.Equal(0, _transport.Calls);
    }

    [Fact]
    public async Task RedirectIsNeverFollowed()
    {
        _transport.Status = HttpStatusCode.TemporaryRedirect;
        await Assert.ThrowsAsync<NetworkPolicyException>(() => _client.GetAsync(CloudFile));
        Assert.Equal(1, _transport.Calls);
    }
}
