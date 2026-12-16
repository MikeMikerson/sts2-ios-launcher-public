using STS2Mobile.Platform;

namespace STS2Mobile.Platform.Tests;

public sealed class CloudStorageSettingsTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "cloud-host-policy-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public void DefaultsToRestrictedAndPersistsBothChoices()
    {
        Assert.False(CloudStorageSettings.Read(_folder));
        CloudStorageSettings.Write(_folder, true);
        Assert.True(CloudStorageSettings.Read(_folder));
        CloudStorageSettings.Write(_folder, false);
        Assert.False(CloudStorageSettings.Read(_folder));
        File.WriteAllText(Path.Combine(_folder, CloudStorageSettings.FileName), "invalid");
        Assert.False(CloudStorageSettings.Read(_folder));
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
    }
}
