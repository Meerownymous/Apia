using Apia.Composition;
using Apia.Identity;
using Apia.Memory;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Apia.Tests.Query;
using Xunit;

namespace Apia.Tests.Contract;

/// <summary>What a blueprint built in a storage promises on every backend.</summary>
public sealed class StorageTests
{
    [SkippableTheory]
    [ClassData(typeof(Storages))]
    public async Task Memory_HoldsWhatABranchCommits(IStorage storage)
    {
        var memory = new Blueprint(
            new IdentityFor<User>(user => user.UserId)
        )
            .In(storage);
        var ada = new User(Guid.NewGuid(), "Ada");
        var branch = memory.Branches()
            .Branch();
        await branch.Save(ada);
        await branch.Commit();

        Assert.Equal(
            ada,
            await memory.Recall()
                .Vault<User>()
                .Entity(ada.UserId)
                .Match(found => found, _ => throw new InvalidOperationException("NotFound"))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(DurableStorages))]
    public async Task Memory_HoldsWhatAnEarlierMemoryOfItsStorageCommitted(IStorage storage)
    {
        var blueprint = new Blueprint(
            new IdentityFor<User>(user => user.UserId)
        );
        var ada = new User(Guid.NewGuid(), "Ada");
        var branch = blueprint.In(storage)
            .Branches()
            .Branch();
        await branch.Save(ada);
        await branch.Commit();

        Assert.Equal(
            ada,
            await blueprint.In(storage)
                .Recall()
                .Vault<User>()
                .Entity(ada.UserId)
                .Match(found => found, _ => throw new InvalidOperationException("NotFound"))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(WarpedStorages))]
    public async Task Memory_AnswersThroughTheWarpsOfItsStorage(IStorage storage) =>
        Assert.Equal(
            7,
            await new Blueprint(
                new IdentityFor<Post>(post => post.PostId)
            )
                .In(storage)
                .Projection(
                    new PostCountQuery(Guid.NewGuid())
                )
        );
}
