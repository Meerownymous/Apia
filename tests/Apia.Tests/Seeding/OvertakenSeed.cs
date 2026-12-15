using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Test.Shared.Seeding;
using Apia.Tests.Entities;
using OneOf;

namespace Apia.Tests.Seeding;

/// <summary>A user that another branch of the memory saves while this one stages them, so that planting answers Stale.</summary>
public sealed class OvertakenSeed(IMemory memory, User user) : IPlantable
{
    public async Task Stage(IBranch branch)
    {
        await branch.Entities<User>()
            .Entity(user.UserId);
        await new Seed<User>(user)
            .Plant(memory);
        await branch.Save(user with { Username = "overtaken" });
    }

    public Task<OneOf<Committed, Stale>> Plant(IMemory target) =>
        new Scenario(this)
            .Plant(target);
}
