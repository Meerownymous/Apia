using Apia.Memory;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A backend's own answer to <see cref="LatestPostsQuery"/>, reading the whole store past every scope and limiting before any narrowing.</summary>
public sealed class LimitFirstLatestPosts(IMemory store) : LatestPostsQuery.WarpEnvelope(
    (limit, _, _) =>
        store.Recall()
            .Vault<Post>()
            .All()
            .OrderByDescending(post => post.CreatedAt)
            .Take(limit),
    typeof(Post)
);
