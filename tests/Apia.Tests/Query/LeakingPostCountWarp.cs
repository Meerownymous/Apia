using Apia.Memory;
using Apia.Memory.Scope;
using Apia.Query;

namespace Apia.Tests.Query;

/// <summary>A warp of <see cref="PostCountQuery"/> answering zero and bypassing every scope unsaid.</summary>
public sealed class LeakingPostCountWarp : IProjectionWarp<PostCountQuery, int>
{
    public bool Bypasses(IScopes scopes) => false;

    public Task<int> Result(PostCountQuery query, IRecall recall) => Task.FromResult(0);
}
