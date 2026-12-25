using Apia.Memory;
using Apia.Test.Shared.Seeding;
using Apia.Tests.Entities;

namespace Apia.Tests.Seeding;

/// <summary>A change of a stored post that is always Stale, for another branch changes the post first.</summary>
public sealed class OutrunPost(IMemory memory, Post post)
    : PlantableEnvelope(async branch =>
    {
        var storedPost = await branch.Entities<Post>()
            .EntityOrThrow(post.PostId);
        await branch.Save(storedPost with { Content = "slower" });
        await new Seed<Post>(post with { Content = "faster" })
            .Plant(memory);
    });
