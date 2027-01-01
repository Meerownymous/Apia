using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>
/// Warp of <see cref="AllPostsQuery"/> that reads every post through its recall and reverses the order.
/// </summary>
public sealed class ReversedAllPostsWarp() : AggregateWarpEnvelope<NoTerms<AllPostsQuery>, Post>(
#pragma warning disable APIA6004 // stands for a warp that reads through its recall
    (_, recall, _) =>
#pragma warning restore APIA6004
        recall.Entities<Post>()
            .All()
            .Reverse()
);
