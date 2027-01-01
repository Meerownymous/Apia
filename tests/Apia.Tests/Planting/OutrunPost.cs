using Apia.Memory;
using Apia.Test.Shared;
using Apia.Test.Shared.Planting;
using Apia.Tests.Entities;

namespace Apia.Tests.Planting;

/// <summary>Change to a stored post that is always Stale, because another branch changes the post first.</summary>
public sealed class OutrunPost(IMemory memory, Post post)
    : PlantableEnvelope(async branch =>
    {
        var storedPost = await AssertBranch.Finds(() =>
            branch.Entities<Post>()
                .Entity(post.PostId)
        );
        await branch.Save(storedPost with { Content = "slower" });
        await new PlantableEntity<Post>(post with { Content = "faster" })
            .Plant(memory);
    });
