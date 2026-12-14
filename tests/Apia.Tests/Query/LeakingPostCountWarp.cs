using Apia.Query;

namespace Apia.Tests.Query;

/// <summary>A warp of <see cref="PostCountQuery"/> answering zero and bypassing every scope unsaid.</summary>
public sealed class LeakingPostCountWarp() : ProjectionWarpEnvelope<PostCountQuery.Terms, int>(
    (_, _) => Task.FromResult(0),
    _ => false
);
