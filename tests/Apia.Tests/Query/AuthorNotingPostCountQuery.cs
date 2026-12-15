using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>How many posts one author has written, noting the author in the given list each time it is asked.</summary>
public sealed class AuthorNotingPostCountQuery(Guid authorId, List<Guid> askings) : ProjectionQueryEnvelope<int>(
    async recall =>
    {
        askings.Add(authorId);
        return await recall.Entities<Post>()
            .All()
            .CountAsync(post => post.AuthorId == authorId);
    }
);
