using Apia.Test.Shared.Seeding;
using Apia.Tests.Entities;

namespace Apia.Tests.Seeding;

/// <summary>The given post, saved after the branch has read the post with another id.</summary>
public sealed class PostAfterReading(Guid readId, Post post)
    : PlantableEnvelope(async branch =>
    {
        await branch.Entities<Post>()
            .Entity(readId);
        await branch.Save(post);
    });
