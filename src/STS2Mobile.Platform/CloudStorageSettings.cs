namespace STS2Mobile.Platform;

/// <summary>Opt-in to cloud transfer hosts outside the default allowlist.</summary>
public static class CloudStorageSettings
{
    public const string FileName = "cloud-allow-other-hosts";

    public static bool Read(string launcherFolder)
    {
        try { return File.ReadAllText(Path.Combine(launcherFolder, FileName)).Trim() == "1"; }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return false; }
    }

    public static void Write(string launcherFolder, bool allowOtherHosts)
    {
        Directory.CreateDirectory(launcherFolder);
        string path = Path.Combine(launcherFolder, FileName);
        string temporary = path + ".partial";
        File.WriteAllText(temporary, allowOtherHosts ? "1\n" : "0\n");
        File.Move(temporary, path, overwrite: true);
    }
}
