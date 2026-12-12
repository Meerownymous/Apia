using Apia.Memory;
using Apia.File;
using Apia.Memory.Store;
using Apia.Query;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Xunit;

namespace Apia.Tests.File;

public sealed class IndexedEntityFilesTests
{
    [Fact]
    public async Task Changes_ErasesAdjoiningEntitiesAsOneRun_WhenTheyAreRemovedTogether()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var users = Enumerable.Range(0, 300)
            .Select(index => new User(Guid.NewGuid(), $"user-{index}"))
            .ToList();
        // More than the log holds changed, so the commit is merged and the bodies lie one behind another.
        var seedingBranch = new DeterminismVerifyingMemory(
            new FileMemory(directory, new ExampleBlueprint())
        )
            .Branches()
            .Branch();
        foreach (var user in users)
            await seedingBranch.Save(user);
        await seedingBranch.Commit();

        Assert.Equal(
            1,
            (
                await new IndexedEntityFiles<User>(directory, new SystemTextEntityJson<User>())
                    .Changes(
                        new Dictionary<Guid, Versioned<User>>(),
                        users.Select(user => user.UserId)
                            .ToList(),
                        await new FileCommitLog(directory)
                            .State()
                    )
            )
                .Count(step => step.Match(_ => false, erasure => true, _ => false, _ => false, _ => false))
        );
    }
}
