using Apia.Test.Shared.Seeding;
using Apia.Tests.Entities;
using Apia.Tests.Query;

namespace Apia.Tests.Seeding;

/// <summary>One more post of the author, saved once the branch has counted theirs.</summary>
public sealed class PostAfterCounting(Guid authorId)
    : PlantableEnvelope(async branch =>
    {
        await branch.Recall()
            .Projection(
                new PostCountQuery(authorId)
            );
        await branch.Save(
            new Post(Guid.NewGuid(), authorId, "post", 0, DateTime.UnixEpoch)
        );
    });
