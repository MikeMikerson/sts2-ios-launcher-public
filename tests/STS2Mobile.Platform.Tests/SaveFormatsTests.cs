using System.Text;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Migrations;

namespace STS2Mobile.Platform.Tests
{
    // A game reads the formats up to its own; it would write a newer save back without what it does not know.
    public sealed class SaveFormatsTests
    {
        private static readonly SaveFormats Game = new(new Dictionary<string, int> { ["SerializableProgress"] = 25, ["SerializableRun"] = 22, ["RunHistory"] = 12 });

        private static (string, byte[]) File(string name, string content) => (name, Encoding.UTF8.GetBytes(content));

        [Theory]
        [InlineData("profile1/saves/progress.save", 27, 25)]
        [InlineData("profile3/saves/current_run.save", 23, 22)]
        [InlineData("profile1/saves/current_run_mp.save", 23, 22)]
        [InlineData("profile1/saves/history/1790845763.run", 13, 12)]
        public void ASaveOfANewerGameIsNamed(string name, int version, int supported) =>
            Assert.Equal([new NewerSave(name, version, supported)], Game.NewerThanGame([File(name, $$"""{"schema_version": {{version}}}""")]));

        [Theory]
        [InlineData("profile1/saves/progress.save", """{"schema_version": 25}""")]
        [InlineData("profile1/saves/progress.save", """{"schema_version": 3}""")]
        [InlineData("profile1/saves/progress.save", """{"wins": 4}""")]
        [InlineData("profile1/saves/progress.save", "not JSON")]
        [InlineData("profile1/saves/prefs.save", """{"schema_version": 99}""")]
        [InlineData("profile1/saves/notes.txt", """{"schema_version": 99}""")]
        public void AnyOtherFilePasses(string name, string content) => Assert.Empty(Game.NewerThanGame([File(name, content)]));

        [Fact]
        public void ReadsTheNewestVersionOfEachTypeFromTheMigrations()
        {
            var formats = SaveFormats.Read(typeof(SaveFormatsTests).Assembly.Location);
            Assert.Equal(new Dictionary<string, int> { ["SerializableProgress"] = 27, ["SerializableRun"] = 22 }, formats.Versions);
        }

        [Migration(typeof(SerializableProgress), 26, 27)]
        private sealed class NewestProgress;

        [Migration(typeof(SerializableProgress), 25, 26)]
        private sealed class EarlierProgress;

        [Migration(typeof(SerializableRun), 21, 22)]
        private sealed class NewestRun;
    }
}

// As the game declares them.
namespace MegaCrit.Sts2.Core.Saves
{
    internal sealed class SerializableProgress;

    internal sealed class SerializableRun;
}

namespace MegaCrit.Sts2.Core.Saves.Migrations
{
#pragma warning disable CS9113 // read from the metadata only
    [AttributeUsage(AttributeTargets.Class)]
    internal sealed class MigrationAttribute(Type saveType, int fromVersion, int toVersion) : Attribute;
#pragma warning restore CS9113
}
