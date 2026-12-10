using Apia.Memory;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A warp of <see cref="PostCountQuery"/> answering the given count.</summary>
public sealed class GivenPostCountWarp(int count) : IProjectionWarp<PostCountQuery, int>
{
    public bool HoldsWithin(IScopes scopes) => !scopes.Covers<Post>();

    public Task<int> Result(PostCountQuery query, IRecall recall) => Task.FromResult(count);
}
