using Apia.Test.Shared.Planting;
using Apia.Tests.Entities;
using Apia.Tests.Query;

namespace Apia.Tests.Planting;

/// <summary>New post of an author that is saved after the branch has counted the author's posts.</summary>
public sealed class PostAfterCounting(Guid authorId)
    : PlantableEnvelope(async branch =>
    {
        await branch.Recall()
            .Projection(new PostCountQuery(authorId));
        await branch.Save(new Post(Guid.NewGuid(), authorId, "post", 0, DateTime.UnixEpoch));
    });
