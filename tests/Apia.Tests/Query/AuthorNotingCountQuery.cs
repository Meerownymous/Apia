using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>Number of posts of an author, with the author noted each time.</summary>
public sealed class AuthorNotingCountQuery(Guid authorId, List<Guid> askings) : ProjectionQueryEnvelope<int>(
    async recall =>
    {
        askings.Add(authorId);
        return await recall.Entities<Post>()
            .All()
            .CountAsync(post => post.AuthorId == authorId);
    }
);
