using Apia.Memory;
using Apia.File;
using Apia.Query;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Xunit;

namespace Apia.Tests.File;

/// <summary>A read of a file memory waits for the moves that make a commit visible.</summary>
public sealed class FileReadTests
{
    [Fact]
    public async Task Entities_Entity_Answers_WhileAnotherHolderHasTheDirectorysCommitTurn()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var memory = new DeterminismVerifyingMemory(
            new FileMemory(directory, new ExampleBlueprint())
        );
        var user = new User(Guid.NewGuid(), "seeded");
        var seedingBranch = memory.NewBranch();
        await seedingBranch.Save(user);
        await seedingBranch.Commit();
        // The commit turn is taken from outside the memory and held for as long as the read is given to
        // answer, so the test does not depend on catching a commit of its own in mid-flight.
        await using var held = new FileStream(
            Path.Combine(directory, ".apia.turn"),
            FileMode.OpenOrCreate,
            FileAccess.ReadWrite,
            FileShare.None
        );
        var reading = memory.Entities<User>()
            .Entity(user.UserId);

        Assert.Same(
            reading,
            await Task.WhenAny(
                reading,
                Task.Delay(
                    TimeSpan.FromSeconds(5)
                )
            )
        );
    }
}
