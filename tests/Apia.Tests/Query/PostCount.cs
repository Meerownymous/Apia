using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>How many posts one author has written; the author is readable for an override.</summary>
public sealed record PostCount(Guid AuthorId) : IProjectionQuery<int>
{
    public IEnumerable<Type> ReadTypes() => new[] { typeof(Post) };

    public async Task<int> Result(IRecall recall)
        => await recall.Vault<Post>().All().CountAsync(post => post.AuthorId == AuthorId);
}
