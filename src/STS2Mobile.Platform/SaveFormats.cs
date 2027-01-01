using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.Json;

namespace STS2Mobile.Platform;

/// <summary>A save file in a newer format than the game on this device writes.</summary>
public sealed record NewerSave(string Name, int Version, int Supported);

/// <summary>The saves were written by a newer version of the game than the one on this device, which would lose part of them.</summary>
public sealed class NewerSavesException(IReadOnlyList<NewerSave> files)
    : Exception("Saves in a newer format than the game's: " + string.Join(", ", files.Select(file => $"{file.Name} {file.Version} (game {file.Supported})")))
{
    public IReadOnlyList<NewerSave> Files { get; } = files;
}

/// <summary>
/// The save formats one build of the game knows. Each save file holds its <c>schema_version</c>, and the game brings older ones up to
/// its own with migrations. It opens a newer one too, but writes it back in its own format, without what it does not know: the
/// statistics a later version added are gone.
/// </summary>
/// <param name="versions">The newest version of each save type, by the type's name.</param>
public sealed class SaveFormats(IReadOnlyDictionary<string, int> versions)
{
    private const string MigrationAttribute = "MigrationAttribute";

    public IReadOnlyDictionary<string, int> Versions => versions;

    /// <summary>
    /// Reads the formats from the game's assembly: every migration is marked with the save type it is for, the version it starts from
    /// and the one it makes. A type with no migration has never changed and is not in the list.
    /// </summary>
    public static SaveFormats Read(string gameAssembly)
    {
        var newest = new Dictionary<string, int>(StringComparer.Ordinal);
        using var file = new PEReader(File.OpenRead(gameAssembly));
        var metadata = file.GetMetadataReader();
        foreach (var handle in metadata.CustomAttributes)
        {
            var attribute = metadata.GetCustomAttribute(handle);
            if (attribute.Constructor.Kind != HandleKind.MethodDefinition) continue;
            var type = metadata.GetTypeDefinition(metadata.GetMethodDefinition((MethodDefinitionHandle)attribute.Constructor).GetDeclaringType());
            if (!metadata.StringComparer.Equals(type.Name, MigrationAttribute)) continue;
            var value = metadata.GetBlobReader(attribute.Value);
            value.ReadUInt16(); // prolog
            string saveType = value.ReadSerializedString()!.Split(',')[0];
            saveType = saveType[(saveType.LastIndexOf('.') + 1)..];
            value.ReadInt32();
            int to = value.ReadInt32();
            newest[saveType] = Math.Max(to, newest.GetValueOrDefault(saveType));
        }
        return new SaveFormats(newest);
    }

    /// <summary>The save files this build would write back with something missing.</summary>
    public IReadOnlyList<NewerSave> NewerThanGame(IEnumerable<(string Name, byte[] Content)> files)
    {
        var newer = new List<NewerSave>();
        foreach (var (name, content) in files)
            if (TypeOf(name) is { } type && versions.TryGetValue(type, out int supported) && VersionOf(content) is { } version && version > supported)
                newer.Add(new NewerSave(name, version, supported));
        return newer;
    }

    /// <summary>The game's type for a save file, or null for a file with no format version.</summary>
    private static string? TypeOf(string name) => name[(name.LastIndexOf('/') + 1)..] switch
    {
        "progress.save" => "SerializableProgress",
        "current_run.save" or "current_run_mp.save" => "SerializableRun",
        "prefs.save" => "PrefsSave",
        "profile.save" => "ProfileSave",
        var file when file.EndsWith(".run", StringComparison.Ordinal) => "RunHistory",
        _ => null,
    };

    /// <summary>The file's <c>schema_version</c>, or null when it is not a save with one.</summary>
    public static int? VersionOf(byte[] content)
    {
        try
        {
            using var document = JsonDocument.Parse(content);
            return document.RootElement.ValueKind == JsonValueKind.Object && document.RootElement.TryGetProperty("schema_version", out var version)
                && version.TryGetInt32(out int number) ? number : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
