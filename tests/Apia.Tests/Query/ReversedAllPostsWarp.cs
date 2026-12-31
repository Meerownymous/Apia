using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>
/// Warp of <see cref="AllPostsQuery"/> that reads every post through its recall and reverses the order.
/// </summary>
public sealed class ReversedAllPostsWarp() : AggregateWarpEnvelope<NoTerms<AllPostsQuery>, Post>(
#pragma warning disable APIA7003_WarpRecall // stands for a warp that reads through its recall
    (_, recall, _) =>
#pragma warning restore APIA7003_WarpRecall
        recall.Entities<Post>()
            .All()
            .Reverse()
);
