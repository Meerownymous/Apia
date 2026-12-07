using Apia.Memory;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A backend's own answer to <see cref="LatestPostsQuery"/>, reading the whole store past every scope, narrowed by the condition it is offered before it limits.</summary>
public sealed class NarrowedLatestPosts(IMemory store) : LatestPostsQuery.WarpEnvelope(
    (limit, _, conditions) =>
        store.Recall()
            .Vault<Post>()
            .Matching(
                conditions.Condition<Post>()
                    .Statement()
            )
            .OrderByDescending(post => post.CreatedAt)
            .Take(limit),
    typeof(Post)
);
