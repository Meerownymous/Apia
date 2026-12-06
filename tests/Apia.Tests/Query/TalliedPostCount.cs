using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>How many posts one author has written, noting the author in the given list each time it is asked.</summary>
public sealed record TalliedPostCount(Guid AuthorId, List<Guid> Askings) : IProjectionQuery<int>
{
    public async Task<int> Result(IRecall recall)
    {
        Askings.Add(AuthorId);
        return await recall.Vault<Post>().All().CountAsync(post => post.AuthorId == AuthorId);
    }
}
