using Apia.Composition;
using Apia.Identity;
using Apia.Memory;
using Apia.Test.Shared.Seeding;
using Apia.Test.Shared.Theories;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Seeding;

public sealed class PlantableEnvelopeTests
{
    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Plant_SavesWhatTheEnvelopeWraps(ITheoryMemory backend)
    {
        var memory = new Blueprint(
            new IdentityFor<User>(user => user.UserId)
        )
            .In(backend);
        var ada = new User(Guid.NewGuid(), "Ada");
        await new NamedAda(ada.UserId)
            .Plant(memory);

        Assert.Equal(
            "Ada",
            await memory.Entity<User>(ada.UserId)
                .Match(found => found.Username, _ => "NotFound")
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Stage_LeavesTheCommitToTheCaller(ITheoryMemory backend)
    {
        var memory = new Blueprint(
            new IdentityFor<User>(user => user.UserId)
        )
            .In(backend);
        var userId = Guid.NewGuid();
        await new NamedAda(userId)
            .Stage(
                memory.Branches()
                    .Branch()
            );

        Assert.True(
            await memory.Entity<User>(userId)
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
