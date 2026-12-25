using Apia.Memory;
using System.Text;
using Apia.File;
using Apia.Identity;
using Apia.Query;
using Apia.Tests.Counting;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Xunit;

namespace Apia.Tests.Cost;

/// <summary>Tests of how many entities File parses to read one by its id.</summary>
public sealed class PointReadTests
{
    [Fact]
    public async Task Entities_Entity_Answers_WhenAnotherEntitysStoredFormCannotBeParsed()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var memory = new DeterminismVerifyingMemory(
            new FileMemory(directory, new ExampleBlueprint())
        );
        var sought = new User(Guid.NewGuid(), "sought");
        var branch = memory.NewBranch();
        await branch.Save(sought);
        await branch.Save(
            new User(Guid.NewGuid(), "spoiled")
        );
        await branch.Commit();
        // The bytes of one entity are damaged in place, so it cannot be parsed and all others stay as they are. If the
        // read of another id succeeds, it did not parse the damaged one.
        foreach (var stored in Directory.EnumerateFiles(directory))
            await System.IO.File.WriteAllBytesAsync(
                stored,
                Encoding.UTF8.GetBytes(
                    Encoding.UTF8.GetString(
                        await System.IO.File.ReadAllBytesAsync(stored)
                    ).Replace("\"spoiled\"", "#########")
                )
            );

        Assert.Equal(
            sought,
            await memory.Entities<User>()
                .Entity(sought.UserId)
                .Match(found => found, _ => throw new InvalidOperationException("NotFound"))
        );
    }

    [Theory]
    [InlineData(1)]
    [InlineData(1000)]
    public async Task Entities_Entity_ParsesOneEntity_HoweverManyAreStored(int stored)
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var bodySizes = new List<int>();
        var seedingBranch = new DeterminismVerifyingMemory(
            new FileMemory(directory, new ExampleBlueprint())
        ).NewBranch();
        // The numbers start at one, for no backend stores an id of only zeroes, as
        // docs/adr/0014-an-id-of-all-zeroes-identifies-nothing.md says.
        foreach (var index in Enumerable.Range(1, stored))
            await seedingBranch.Save(
                new User(
                    Guid.ParseExact($"{index:x32}", "N"),
                    $"user-{index}"
                )
            );
        await seedingBranch.Commit();
        // The store is made by hand here, so the test can count what File gives to the parser.
        await new FileStore<User>(
            new IdVerifyingIdentity<User>(new ExampleIdentities()),
            new DirectoryFileChangeSet(
                directory,
                new DirectoryGuard(
                    directory,
                    ".apia.visible",
                    new SemaphoreSlim(1, 1)
                ),
                new FileCommitLog(directory)
            ),
            new SharedDirectoryGuard(directory, ".apia.visible"),
            new IndexedEntityFiles<User>(
                directory,
                new BodySizeNotingJson<User>(new SystemTextEntityJson<User>(), bodySizes)
            )
        ).Entity(
            Guid.ParseExact($"{stored:x32}", "N")
        );

        Assert.Single(bodySizes);
    }
}
