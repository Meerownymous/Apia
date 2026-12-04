using Apia.File;
using Apia.Query;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Xunit;

namespace Apia.Tests.File;

/// <summary>
/// What a read of a file memory waits for. A read used to take the very turn a commit holds across the
/// serialising of a whole entity type and the flush of that type's file to disk, so a reader beside a
/// stream of commits paid for all of it. It waits for the moves that make a commit visible instead,
/// and <see cref="Contract.CommitVisibilityTests"/> is what holds it to still waiting for those.
/// </summary>
public sealed class FileReadTests
{
    [Fact]
    public async Task Vault_Entity_Answers_WhileAnotherHolderHasTheDirectorysCommitTurn()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var memory = new FileMemory(directory, new ExampleIdentities(), new EmptyOverrides());
        var user = new User(Guid.NewGuid(), "seeded");
        var seeding = memory.Branches().Branch();
        await seeding.Save(user);
        await seeding.Commit();
        // The commit turn is taken from outside the memory and held for as long as the read is given to
        // answer, so the test does not depend on catching a commit of its own in mid-flight.
        await using var held = new FileStream(
            Path.Combine(directory, ".apia.turn"),
            FileMode.OpenOrCreate,
            FileAccess.ReadWrite,
            FileShare.None);
        var reading = memory.Recall().Vault<User>().Entity(user.UserId);

        Assert.Same(reading, await Task.WhenAny(reading, Task.Delay(TimeSpan.FromSeconds(5))));
    }
}
