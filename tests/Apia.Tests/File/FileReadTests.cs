using Apia.Memory;
using Apia.File;
using Apia.Query;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Xunit;

namespace Apia.Tests.File;

/// <summary>Tests that a read of a file memory waits while a commit moves its files.</summary>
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
        // The test takes the turn of the commits itself and keeps it while the read should wait. So it does not depend
        // on the moment at which a real commit runs.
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
