using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>
/// A warp of <see cref="AllPostsQuery"/> that reads every post through its recall and reverses their order.
/// </summary>
public sealed class ReversedAllPostsWarp() : AggregateWarpEnvelope<AllPostsQuery.Terms, Post>(
    (_, recall, _) =>
        recall.Entities<Post>()
            .All()
            .Reverse()
);
