using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>The ids of one author's posts, sorted, held in a list inside the answer.</summary>
public sealed class AuthoredPostIdsQuery(Guid authorId) : ProjectionQueryEnvelope<AuthoredPostIds>(
    async recall =>
        new AuthoredPostIds(
            authorId,
            await recall.Entities<Post>()
                .All()
                .Where(post => post.AuthorId == authorId)
                .Select(post => post.PostId)
                .OrderBy(id => id)
                .ToListAsync()
        )
);
