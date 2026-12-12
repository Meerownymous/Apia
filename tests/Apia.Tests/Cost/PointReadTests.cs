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

/// <summary>What a point read costs the file backend, counted in entities parsed.</summary>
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
        var branch = memory.Branches()
            .Branch();
        await branch.Save(sought);
        await branch.Save(
            new User(Guid.NewGuid(), "spoiled")
        );
        await branch.Commit();
        // The spoiled entity's own bytes are made unparseable without moving any other entity's, wherever the
        // directory holds them: a read that answers for the sought id proves it never looked at the rest.
        foreach (var stored in Directory.EnumerateFiles(directory))
            await System.IO.File.WriteAllBytesAsync(
                stored,
                Encoding.UTF8.GetBytes(
                    Encoding.UTF8.GetString(
                        await System.IO.File.ReadAllBytesAsync(stored)
                    )
                        .Replace("\"spoiled\"", "#########")
                )
            );

        Assert.Equal(
            sought,
            await memory.Entity<User>(sought.UserId)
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
        )
            .Branches()
            .Branch();
        // Counted from one: an id of all zeroes identifies nothing and no backend stores one, which
        // docs/adr/0014-an-id-of-all-zeroes-identifies-nothing.md states.
        foreach (var index in Enumerable.Range(1, stored))
            await seedingBranch.Save(
                new User(
                    Guid.ParseExact($"{index:x32}", "N"),
                    $"user-{index}"
                )
            );
        await seedingBranch.Commit();
        // Composed by hand, so that what the file hands to a parse is counted where it happens.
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
                new BodySizeNotingEntityJson<User>(new SystemTextEntityJson<User>(), bodySizes)
            )
        )
            .Entity(
                Guid.ParseExact($"{stored:x32}", "N")
            );

        Assert.Single(bodySizes);
    }
}
