using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Test.Shared.Seeding;
using Apia.Tests.Entities;

namespace Apia.Tests.Seeding;

/// <summary>User whose commit is Stale, because another branch saves the same user first.</summary>
public sealed class OvertakenSeed(IMemory memory, User user)
    : PlantableEnvelope(async branch =>
    {
        await branch.Entities<User>()
            .Entity(user.UserId);
        await new Seed<User>(user)
            .Plant(memory);
        await branch.Save(user with { Username = "overtaken" });
    });
