using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Seeding;
using Apia.Tests.Entities;
using OneOf;

namespace Apia.Tests.Seeding;

/// <summary>A seed that reads its user while staging and lets another branch of the memory write them meanwhile.</summary>
public sealed class OvertakenSeed(IMemory memory, User user) : IPlantable
{
    public async Task Stage(IBranch branch)
    {
        await branch.Recall()
            .Vault<User>()
            .Entity(user.UserId);
        await new Seed<User>(user)
            .Plant(memory);
        await branch.Save(user with { Username = "overtaken" });
    }

    public Task<OneOf<Committed, Stale>> Plant(IMemory target) =>
        new Scenario(this)
            .Plant(target);
}
