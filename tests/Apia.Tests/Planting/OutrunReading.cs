using Apia.Memory;
using Apia.Query;
using Apia.Test.Shared.Planting;
using Apia.Tests.Entities;
using Apia.Tests.Query;

namespace Apia.Tests.Planting;

/// <summary>New user whose commit is Stale, because another branch adds a post after all posts were read.</summary>
public sealed class OutrunReading(IMemory memory)
    : PlantableEnvelope(async branch =>
    {
        await branch.Aggregate(new AllPostsQuery())
            .ToListAsync();
        await branch.Aggregate(new AllEntitiesQuery<User>())
            .ToListAsync();
        await new AnyPost()
            .Plant(memory);
        await branch.Save(new User(Guid.NewGuid(), "Ada"));
    });
