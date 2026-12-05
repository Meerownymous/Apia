using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A backend's own answer to <see cref="PostCount"/>, counting the author's posts by a condition every backend evaluates.</summary>
public sealed class ConditionedPostCount : IProjectionOverride<PostCount, int>
{
    public async Task<int> Result(PostCount query, IRecall recall)
        => await recall.Vault<Post>().Matching(post => post.AuthorId == query.AuthorId).CountAsync();
}
