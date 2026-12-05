using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>The ids of one author's posts, sorted, held in a list inside the answer.</summary>
public sealed record AuthoredPostIds(Guid AuthorId) : IProjectionQuery<AuthoredPosts>
{
    public async Task<AuthoredPosts> Result(IRecall recall)
        => new(
            AuthorId,
            await recall.Vault<Post>().All()
                .Where(post => post.AuthorId == AuthorId)
                .Select(post => post.PostId)
                .OrderBy(id => id)
                .ToListAsync());
}
