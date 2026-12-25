using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A query for the number of posts of an author, which notes the author each time it is asked.</summary>
public sealed class AuthorNotingCountQuery(Guid authorId, List<Guid> askings) : ProjectionQueryEnvelope<int>(
    async recall =>
    {
        askings.Add(authorId);
        return await recall.Entities<Post>()
            .All()
            .CountAsync(post => post.AuthorId == authorId);
    }
);
