using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A warp of <see cref="AllPostsQuery"/> answering every post in reverse order, through its recall.</summary>
public sealed class ReversedAllPostsWarp() : AggregateWarpEnvelope<AllPostsQuery.Terms, Post>(
    (_, recall, _) =>
        recall.Entities<Post>()
            .All()
            .Reverse()
);
