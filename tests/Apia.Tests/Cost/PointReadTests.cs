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
    public async Task Vault_Entity_Answers_WhenAnotherEntitysStoredFormCannotBeParsed()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var memory = new FileMemory(directory, new ExampleIdentities(), new EmptyWarps());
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
            await memory.Recall()
                .Vault<User>()
                .Entity(sought.UserId)
                .Match(found => found, _ => throw new InvalidOperationException("NotFound"))
        );
    }

    [Theory]
    [InlineData(1)]
    [InlineData(1000)]
    public async Task Vault_Entity_ParsesOneEntity_HoweverManyAreStoredUnderTheType(int stored)
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var parsed = new List<int>();
        var seeding = new FileMemory(directory, new ExampleIdentities(), new EmptyWarps())
            .Branches()
            .Branch();
        // Counted from one: an id of all zeroes identifies nothing and no backend stores one, which
        // docs/adr/0014-an-id-of-all-zeroes-identifies-nothing.md states.
        foreach (var index in Enumerable.Range(1, stored))
            await seeding.Save(
                new User(
                    Guid.ParseExact($"{index:x32}", "N"),
                    $"user-{index}"
                )
            );
        await seeding.Commit();
        // Composed by hand, so that what the file hands to a parse is counted where it happens.
        var store = new FileStore<User>(
            new GivenIdentity<User>(new ExampleIdentities()),
            new FilePublication(
                directory,
                new DirectoryGuard(
                    directory,
                    ".apia.visible",
                    new SemaphoreSlim(1, 1)
                ),
                new FileCommitLog(directory)
            ),
            new SharedDirectoryGuard(directory, ".apia.visible"),
            new IndexedEntityFile<User>(
                directory,
                new RecordedEntityJson<User>(new EntityJson<User>(), parsed)
            )
        );
        await store.Entity(
            Guid.ParseExact($"{stored:x32}", "N")
        );

        Assert.Single(parsed);
    }
}
