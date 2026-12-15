using Apia.Query;

namespace Apia.Tests.Query;

/// <summary>A warp of <see cref="PostCountQuery"/> answering zero and asking no scope.</summary>
public sealed class LeakingPostCountWarp() : ProjectionWarpEnvelope<PostCountQuery.Terms, int>(
    (_, _, _) => Task.FromResult(0)
);
