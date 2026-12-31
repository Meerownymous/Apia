using Apia.Test.Shared.Planting;
using Apia.Tests.Entities;

namespace Apia.Tests.Planting;

/// <summary>Post that is saved after the branch has read the post with another id.</summary>
public sealed class PostAfterReading(Guid readId, Post post)
    : PlantableEnvelope(async branch =>
    {
        await branch.Entities<Post>()
            .Entity(readId);
        await branch.Save(post);
    });
