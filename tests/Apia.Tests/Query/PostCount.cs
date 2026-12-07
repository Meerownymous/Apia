using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>How many posts one author has written; the author is readable for a warp.</summary>
public sealed class PostCount(Guid authorId) : ProjectionQueryEnvelope<int>(
    new AsProjectionQuery<int>(
        async recall => await recall.Vault<Post>().All().CountAsync(post => post.AuthorId == authorId)
    )
)
{
    public Guid AuthorId { get; } = authorId;
}
