using Apia.Composition;
using Apia.Identity;
using Apia.Memory;
using Apia.Seeding;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Seeding;

public sealed class PlantableEnvelopeTests
{
    [SkippableTheory]
    [ClassData(typeof(Storages))]
    public async Task Plant_SavesWhatTheEnvelopeWraps(IStorage storage)
    {
        var memory = new Blueprint(
            new IdentityFor<User>(user => user.UserId)
        )
            .In(storage);
        var ada = new User(Guid.NewGuid(), "Ada");
        await new NamedAda(ada.UserId)
            .Plant(memory);

        Assert.Equal(
            "Ada",
            await memory.Recall()
                .Vault<User>()
                .Entity(ada.UserId)
                .Match(found => found.Username, _ => "NotFound")
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Storages))]
    public async Task Stage_LeavesTheCommitToTheCaller(IStorage storage)
    {
        var memory = new Blueprint(
            new IdentityFor<User>(user => user.UserId)
        )
            .In(storage);
        var userId = Guid.NewGuid();
        await new NamedAda(userId)
            .Stage(
                memory.Branches()
                    .Branch()
            );

        Assert.True(
            await memory.Recall()
                .Vault<User>()
                .Entity(userId)
                .Match(_ => false, _ => true)
        );
    }

    /// <summary>Ada under the given id, as a scenario of its own.</summary>
    private sealed class NamedAda(Guid userId) : PlantableEnvelope(
        new Seed<User>(
            new User(userId, "Ada")
        )
    );
}
