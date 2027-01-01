using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Test.Shared.Planting;
using Apia.Tests.Entities;

namespace Apia.Tests.Planting;

/// <summary>User whose commit is Stale, because another branch saves the same user first.</summary>
public sealed class OvertakenUser(IMemory memory, User user)
    : PlantableEnvelope(async branch =>
    {
        await branch.Entities<User>()
            .Entity(user.UserId);
        await new PlantableEntity<User>(user)
            .Plant(memory);
        await branch.Save(user with { Username = "overtaken" });
    });
