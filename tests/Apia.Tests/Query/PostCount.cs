using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>
/// How many posts one author has written. The author it asks about is readable, so that an override
/// supplied for this query can answer what was asked.
/// </summary>
public sealed record PostCount(Guid AuthorId) : IProjectionQuery<int>
{
    public IEnumerable<Type> ReadTypes() => new[] { typeof(Post) };

    public async Task<int> Result(IRecall recall)
        => await recall.Vault<Post>().All().CountAsync(post => post.AuthorId == AuthorId);
}
