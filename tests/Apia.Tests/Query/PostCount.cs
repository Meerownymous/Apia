using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>How many posts one author has written; the author is readable for a warp.</summary>
public sealed class PostCount(Guid authorId) : ProjectionQueryEnvelope<int>(
    async recall => await recall.Vault<Post>().All().CountAsync(post => post.AuthorId == authorId)
)
{
// A warp reads these values; the getters stay until a warp receives them another way.
#pragma warning disable APIA1010
    public Guid AuthorId { get; } = authorId;
#pragma warning restore APIA1010
}
