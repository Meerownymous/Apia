using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A backend's own answer to <see cref="PostCountQuery"/>, standing in for a counting statement.</summary>
public sealed class HandWrittenPostCount(int count) : IProjectionWarp<PostCountQuery, int>
{
    public IEnumerable<Type> ReadTypes() => [typeof(Post)];

    public Task<int> Result(PostCountQuery query, IRecall recall) => Task.FromResult(count);
}
