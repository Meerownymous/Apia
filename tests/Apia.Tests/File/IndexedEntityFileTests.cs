using Apia.File;
using Apia.Memory.Store;
using Apia.Query;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Xunit;

namespace Apia.Tests.File;

public sealed class IndexedEntityFileTests
{
    [Fact]
    public async Task Changes_ErasesAdjoiningEntitiesAsOneRun_WhenTheyAreRemovedTogether()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var users = Enumerable.Range(0, 300)
            .Select(index => new User(Guid.NewGuid(), $"user-{index}"))
            .ToList();
        // More than the log holds changed, so the commit is merged and the bodies lie one behind another.
        var seeding = new FileMemory(directory, new ExampleIdentities(), new EmptyWarps())
            .Branches()
            .Branch();
        foreach (var user in users)
            await seeding.Save(user);
        await seeding.Commit();

        Assert.Equal(
            1,
            (
                await new IndexedEntityFile<User>(directory, new EntityJson<User>())
                    .Changes(
                        new Dictionary<Guid, Versioned<User>>(),
                        users.Select(user => user.UserId)
                            .ToList(),
                        await new FileCommitLog(directory)
                            .State()
                    )
            )
                .Count(step => step.Match(_ => false, _ => true, _ => false, _ => false, _ => false))
        );
    }
}
