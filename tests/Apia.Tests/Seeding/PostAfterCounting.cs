using Apia.Test.Shared.Seeding;
using Apia.Tests.Entities;
using Apia.Tests.Query;

namespace Apia.Tests.Seeding;

/// <summary>A new post of the author, saved after the branch has counted the posts of that author.</summary>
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
