using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A warp of <see cref="PostCountQuery"/> answering the given count.</summary>
public sealed class GivenPostCountWarp(int count) : ProjectionWarpEnvelope<PostCountQuery.Terms, int>(
    (_, _) => Task.FromResult(count),
    scopes => scopes.Covers<Post>()
);
