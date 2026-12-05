using Apia.Memory;
using Apia.Memory.Vault;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A backend's own answer to <see cref="PostCount"/>, standing in for a counting statement.</summary>
public sealed class HandWrittenPostCount(int count) : IProjectionWarp<PostCount, int>
{
    public IEnumerable<Type> ReadTypes() => [typeof(Post)];

    public Task<int> Result(PostCount query, IRecall recall, IConditions conditions) => Task.FromResult(count);
}
