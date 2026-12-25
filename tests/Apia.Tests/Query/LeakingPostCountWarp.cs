using Apia.Query;

namespace Apia.Tests.Query;

/// <summary>A faulty warp of <see cref="PostCountQuery"/> that gives zero and never asks for a scope.</summary>
public sealed class LeakingPostCountWarp() : ProjectionWarpEnvelope<PostCountQuery.Terms, int>(
    (_, _, _) => Task.FromResult(0)
);
