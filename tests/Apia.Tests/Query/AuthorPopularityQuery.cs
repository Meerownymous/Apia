using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>The likes of one author's posts, held in a member that JSON leaves out.</summary>
public sealed class AuthorPopularityQuery(Guid authorId) : ProjectionQueryEnvelope<AuthorPopularity>(
    async recall =>
        new AuthorPopularity(
            authorId,
            await recall.Entities<Post>()
                .All()
                .Where(post => post.AuthorId == authorId)
                .Select(post => post.LikeCount)
                .SumAsync()
        )
);
