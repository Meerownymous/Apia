using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A warp of <see cref="PostCountQuery"/> bypassing where the scopes cover posts, answering the number of times it has been asked and noting each ask in the given list.</summary>
public sealed class TimesAskedPostCountWarp(List<int> askings) : ProjectionWarpEnvelope<PostCountQuery.Terms, int>(
    (_, _) =>
    {
        askings.Add(askings.Count + 1);
        return Task.FromResult(askings.Count);
    },
    scopes => scopes.Covers<Post>()
);
