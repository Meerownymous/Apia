using Apia.Memory;
using Apia.Query;
using Apia.Test.Shared.Seeding;
using Apia.Tests.Entities;
using Apia.Tests.Query;

namespace Apia.Tests.Seeding;

/// <summary>A new user whose commit is Stale, for another branch adds a post after all posts were read.</summary>
public sealed class OutrunReading(IMemory memory)
    : PlantableEnvelope(async branch =>
    {
        await branch.Aggregate(new AllPostsQuery())
            .ToListAsync();
        await branch.Aggregate(new AllEntitiesQuery<User>())
            .ToListAsync();
        await new AnyPost()
            .Plant(memory);
        await branch.Save(
            new User(Guid.NewGuid(), "Ada")
        );
    });
