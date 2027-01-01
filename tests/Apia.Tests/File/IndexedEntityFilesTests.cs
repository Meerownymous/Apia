using Apia.Memory;
using Apia.File;
using Apia.Memory.Store;
using Apia.Query;
using Apia.Test.Shared;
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
        var users = Enumerable.Range(0, 1100)
            .Select(index => new User(Guid.NewGuid(), $"user-{index}"))
            .ToList();
        var plantingBranch = new DeterminismVerifyingMemory(new FileMemory(directory, new ExampleBlueprint()))
            .NewBranch();
        foreach (var user in users)
            await plantingBranch.Save(user);
        await AssertBranch.Commits(() => plantingBranch.Commit());

        var logState = await new FileCommitLog(directory)
            .State();
        Assert.Equal(
            1,
            (
                await new IndexedEntityFiles<User>(directory, new SystemTextEntityJson<User>())
                    .Changes(
                        new Dictionary<Guid, Versioned<User>>(),
                        users.Select(user => user.UserId)
                            .ToList(),
                        logState
                    )
            ).Count(step => step.Match(_ => false, erasure => true, _ => false, _ => false, _ => false))
        );
    }
}
