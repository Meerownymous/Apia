using Apia.Memory;
using Apia.Memory.Vault;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A backend's own answer to <see cref="PostCount"/>, counting the author's posts by a condition every backend evaluates, through its recall alone.</summary>
public sealed class ConditionedPostCount : IProjectionWarp<PostCount, int>
{
    public IEnumerable<Type> ReadTypes() => [];

    public async Task<int> Result(PostCount query, IRecall recall, IConditions conditions)
        => await recall.Vault<Post>().Matching(post => post.AuthorId == query.AuthorId).CountAsync();
}
