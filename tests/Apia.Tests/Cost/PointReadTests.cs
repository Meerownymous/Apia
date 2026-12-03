using System.Text;
using Apia.File;
using Apia.Identity;
using Apia.Query;
using Apia.Tests.Counting;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Xunit;

namespace Apia.Tests.Cost;

/// <summary>
/// What a read of one entity costs the file it is stored in. A point read used to deserialise the whole
/// of its type's file to answer for one id, so the commonest read there is grew with everything else
/// stored under the type: two hundred reads over fifty thousand stored entities cost ten seconds, where
/// Postgres answered the same two hundred in forty-seven milliseconds. The cost is counted in the
/// entities a read has to parse rather than in milliseconds, because a clock ticks differently on
/// another machine and a parse does not.
/// </summary>
public sealed class PointReadTests
{
    [Fact]
    public async Task Vault_Entity_Answers_WhenAnotherEntitysStoredFormCannotBeParsed()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var memory = new FileMemory(directory, new ExampleIdentities(), new NoOverrides());
        var sought = new User(Guid.NewGuid(), "sought");
        var branch = memory.Branch();
        await branch.Save(sought);
        await branch.Save(new User(Guid.NewGuid(), "spoiled"));
        await branch.Commit();
        var stored = Directory.EnumerateFiles(directory, "User.*").Single();
        // The spoiled entity's own bytes are made unparseable without moving any other entity's: a read
        // that answers for the sought id proves it never looked at the rest of the type's file.
        await System.IO.File.WriteAllBytesAsync(
            stored,
            Encoding.UTF8.GetBytes(
                Encoding.UTF8.GetString(await System.IO.File.ReadAllBytesAsync(stored))
                    .Replace("\"spoiled\"", "#########")));

        Assert.Equal(
            sought,
            (await memory.Vault<User>().Entity(sought.UserId))
                .Match(found => found, _ => throw new InvalidOperationException("NotFound")));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(1000)]
    public async Task Vault_Entity_ParsesOneEntity_HoweverManyAreStoredUnderTheType(int stored)
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var parsed = new List<int>();
        var seeding = new FileMemory(directory, new ExampleIdentities(), new NoOverrides()).Branch();
        // Counted from one: an id of all zeroes identifies nothing and no backend stores one, which
        // docs/adr/0013-an-id-of-all-zeroes-identifies-nothing.md states.
        foreach (var index in Enumerable.Range(1, stored))
            await seeding.Save(new User(Guid.ParseExact($"{index:x32}", "N"), $"user-{index}"));
        await seeding.Commit();
        // Composed by hand rather than read through the memory, so that what the file hands to a parse
        // is counted where it happens.
        var store = new FileStore<User>(
            new GivenIdentity<User>(new ExampleIdentities()),
            new SolePublication(
                new DirectoryGuard(directory, ".apia.visible", new SemaphoreSlim(1, 1)),
                new FilePublication(directory)),
            new SharedDirectoryGuard(directory, ".apia.visible"),
            new IndexedEntityFile<User>(directory, new RecordedEntityJson<User>(new EntityJson<User>(), parsed)));
        await store.Entity(Guid.ParseExact($"{stored:x32}", "N"));

        Assert.Single(parsed);
    }
}
