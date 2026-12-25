using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A query for the ids of an author's posts, whose answer has a list inside.</summary>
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
