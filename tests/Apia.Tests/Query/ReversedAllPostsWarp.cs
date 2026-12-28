using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>
/// Warp of <see cref="AllPostsQuery"/> that reads every post through its recall and reverses the order.
/// </summary>
public sealed class ReversedAllPostsWarp() : AggregateWarpEnvelope<NoTerms<AllPostsQuery>, Post>(
    (_, recall, _) =>
        recall.Entities<Post>()
            .All()
            .Reverse()
);
