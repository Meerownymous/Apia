using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A warp of <see cref="PostCountQuery"/> answering the given count.</summary>
public sealed class GivenPostCountWarp(int count) : IProjectionWarp<PostCountQuery, int>
{
    public IEnumerable<Type> ReadTypes() => [typeof(Post)];

    public Task<int> Result(PostCountQuery query, IRecall recall) => Task.FromResult(count);
}
