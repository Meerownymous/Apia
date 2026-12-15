using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>How many posts one author has written.</summary>
public sealed class PostCountQuery(Guid authorId) : ProjectionQueryEnvelope<int>(
    new TermedProjectionQuery<PostCountQuery.Terms, int>(
        new Terms(authorId),
        async (terms, recall) =>
            await recall.Entities<Post>()
                .All()
                .CountAsync(post => post.AuthorId == terms.AuthorId)
    )
)
{
    /// <summary>The author whose posts the query counts.</summary>
    public sealed record Terms(Guid AuthorId);
}
