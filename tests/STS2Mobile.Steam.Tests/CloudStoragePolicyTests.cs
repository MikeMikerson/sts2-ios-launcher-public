using STS2Mobile.Steam.Network;

namespace STS2Mobile.Steam.Tests;

public class CloudStoragePolicyTests
{
    public static TheoryData<string> CloudStorageAddresses =>
    [
        "https://cdn.steamusercontent.com/ugc/12345/abc?sig=secret",
        "https://cloud-3.steamusercontent.com/ugc/12345/abc",
        "https://cdn.akamai.steamusercontent.com/ugc/12345/abc",
        "https://steamusercontent-a.akamaihd.net/ugc/12345/abc",
        "https://steamcloud-us-west3.s3.dualstack.us-west-2.amazonaws.com/2868840/abc?X-Amz-Signature=secret",
        "https://steamcloud-fra.s3.eu-central-1.amazonaws.com/2868840/abc?X-Amz-Signature=secret",
        "https://steamcloud-ap1.s3.dualstack.ap-southeast-3.amazonaws.com/2868840/abc",
        "https://steamcloud-us-west3.s3-us-west-2.amazonaws.com/2868840/abc",
        "https://steamcloud-sg.s3-accelerate.amazonaws.com/2868840/abc",
        "https://steamcloud-sg.s3-accelerate.dualstack.amazonaws.com/2868840/abc",
        "https://steamugc-us-west.s3.dualstack.us-west-2.amazonaws.com/2868840/abc",
        "https://steamcloud-tokyo.storage.googleapis.com/2868840/a?sig=secret",
        "https://steamcloud-us-west1.storage.googleapis.com/a",
        "https://steamcloud-hk.storage.googleapis.com/a",
        "https://steamugc-us-west1.storage.googleapis.com/a",
        "https://steamcloudquincy.blob.core.windows.net/a",
        "https://steamcloudlrstyo.blob.core.windows.net/a",
        "https://steamugcquincy.blob.core.windows.net/a",
        "https://steamcloud-sgp.oss-accelerate.aliyuncs.com/2868840/abc?OSSAccessKeyId=key&Signature=secret",
        "https://steamcloud-hkg.oss-accelerate.aliyuncs.com/2868840/abc?OSSAccessKeyId=key&Signature=secret",
        "https://STEAMCLOUD-SGP.oss-accelerate.aliyuncs.com/a",
        "https://steamcloud-sgp.oss-accelerate-overseas.aliyuncs.com/2868840/abc",
        "https://steamcloud-man.oss-ap-southeast-6.aliyuncs.com/2868840/abc",
        "https://steamcloud-ugc-hkg.oss-cn-hongkong.aliyuncs.com/2868840/abc",
        "https://steamcn-sh.oss-cn-shanghai.aliyuncs.com/2868840/abc",
        "https://steamcn-sz.oss-cn-shenzhen.aliyuncs.com/2868840/abc",
    ];

    [Theory]
    [MemberData(nameof(CloudStorageAddresses))]
    public void RecognizesSteamCloudStorage(string address) =>
        Assert.True(SteamNetworkPolicy.IsCloudStorage(new Uri(address)));

    [Theory]
    [MemberData(nameof(CloudStorageAddresses))]
    public void GeneralPolicyStillRefusesSteamCloudStorage(string address) =>
        Assert.False(SteamNetworkPolicy.IsAllowed(new Uri(address)));

    [Theory]
    [InlineData("http://steamcloud-us-west3.s3.dualstack.us-west-2.amazonaws.com/a")]
    [InlineData("https://steamcloud-us-west3.s3.dualstack.us-west-2.amazonaws.com:8443/a")]
    [InlineData("https://user:pw@steamcloud-us-west3.s3.dualstack.us-west-2.amazonaws.com/a")]
    [InlineData("https://steamcloud-us-west3.s3.dualstack.us-west-2.amazonaws.com/a#fragment")]
    [InlineData("https://attacker.s3.dualstack.us-west-2.amazonaws.com/a")]
    [InlineData("https://attacker.s3.us-west-2.amazonaws.com/a")]
    [InlineData("https://steamcloud-us-west3.s3.amazonaws.com/a")]
    [InlineData("https://steamcloud-us-west3.s3.dualstack.us-west-2.amazonaws.com.attacker.test/a")]
    [InlineData("https://x.steamcloud-us-west3.s3.dualstack.us-west-2.amazonaws.com/a")]
    [InlineData("https://steamcloud-.s3.dualstack.us-west-2.amazonaws.com/a")]
    [InlineData("wss://steamcloud-us-west3.s3.dualstack.us-west-2.amazonaws.com/a")]
    [InlineData("https://storage.googleapis.com/steamcloud-tokyo/a")]
    [InlineData("https://attacker.storage.googleapis.com/a")]
    [InlineData("https://steamcloud-tokyo.storage.googleapis.com.attacker.test/a")]
    [InlineData("http://steamcloud-tokyo.storage.googleapis.com/a")]
    [InlineData("https://steamcloud.blob.core.windows.net/a")]
    [InlineData("https://attacker.blob.core.windows.net/a")]
    [InlineData("https://steamcloudquincy.table.core.windows.net/a")]
    [InlineData("https://steamcloudquincy.blob.core.windows.net:8443/a")]
    [InlineData("https://steamcloudaccountnamewaytoolong.blob.core.windows.net/a")]
    [InlineData("https://attacker.oss-accelerate.aliyuncs.com/a")]
    [InlineData("https://oss-accelerate.aliyuncs.com/steamcloud-sgp/a")]
    [InlineData("https://steamcloud-.oss-accelerate.aliyuncs.com/a")]
    [InlineData("https://steamcloud-sgp.oss.aliyuncs.com/a")]
    [InlineData("https://steamcloud-sgp.oss-accelerate.aliyuncs.com.attacker.test/a")]
    [InlineData("https://x.steamcloud-sgp.oss-accelerate.aliyuncs.com/a")]
    [InlineData("https://steamcloud-sgp.oss-cn-hongkong-internal.aliyuncs.com/a")]
    [InlineData("https://steamcloud-sgp.oss-ap-southeast-6-internal.aliyuncs.com/a")]
    [InlineData("https://steamcloud-sgp.sls.aliyuncs.com/a")]
    [InlineData("http://steamcloud-sgp.oss-accelerate.aliyuncs.com/a")]
    [InlineData("https://steamcloud-sgp.oss-accelerate.aliyuncs.com:8443/a")]
    [InlineData("wss://steamcloud-sgp.oss-accelerate.aliyuncs.com/a")]
    [InlineData("wss://steamcloud-hkg.oss-accelerate.aliyuncs.com/a")]
    [InlineData("https://user:pw@steamcloud-sgp.oss-accelerate.aliyuncs.com/a")]
    [InlineData("https://steamcloud-sgp.oss-accelerate.aliyuncs.com/a#fragment")]
    [InlineData("https://steamusercontent.com/a")]
    [InlineData("https://steamusercontent.com.attacker.test/a")]
    [InlineData("https://fakesteamusercontent.com/a")]
    [InlineData("https://-bad.steamusercontent.com/a")]
    [InlineData("http://cdn.steamusercontent.com/a")]
    [InlineData("https://cdn.steamusercontent.com:8443/a")]
    [InlineData("wss://cdn.steamusercontent.com/a")]
    [InlineData("https://user:pw@cdn.steamusercontent.com/a")]
    [InlineData("https://cdn.steamusercontent.com/a#fragment")]
    [InlineData("https://steamusercontent-b.akamaihd.net/a")]
    [InlineData("https://attacker.akamaihd.net/a")]
    [InlineData("https://x.steamusercontent-a.akamaihd.net/a")]
    [InlineData("https://steamusercontent-a.akamaihd.net.attacker.test/a")]
    [InlineData("http://steamusercontent-a.akamaihd.net/a")]
    [InlineData("https://steamusercontent-a.akamaihd.net:8443/a")]
    [InlineData("https://attacker.s3-accelerate.amazonaws.com/a")]
    [InlineData("https://steamugc.blob.core.windows.net/a")]
    [InlineData("https://steamugcaccountnamewaytoolong.blob.core.windows.net/a")]
    [InlineData("https://steamcn-sh.oss-cn-shanghai-internal.aliyuncs.com/a")]
    public void RefusesLookalikeStorage(string address) =>
        Assert.False(SteamNetworkPolicy.IsCloudStorage(new Uri(address)));

    [Theory]
    [InlineData("CDN.STEAMUSERCONTENT.COM", true)]
    [InlineData("STEAMCLOUD-SGP.OSS-ACCELERATE.ALIYUNCS.COM", true)]
    [InlineData("STEAMUGCQUINCY.BLOB.CORE.WINDOWS.NET", true)]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("cdn.steamusercontent.com.", false)]
    public void DirectHostCheckHandlesCaseAndInvalidInputs(string? host, bool expected) =>
        Assert.Equal(expected, SteamNetworkPolicy.IsCloudStorageHost(host));

    [Fact]
    public void DirectHostCheckRefusesOverlongHosts() =>
        Assert.False(SteamNetworkPolicy.IsCloudStorageHost(new string('a', 240) + ".steamusercontent.com"));
}
