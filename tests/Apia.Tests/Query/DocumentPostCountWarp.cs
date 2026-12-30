using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Entities;
using Marten;

namespace Apia.Tests.Query;

/// <summary>Warp of <see cref="PostCountQuery"/> that counts in a Marten store.</summary>
// It notes each author it counts for.
public sealed class DocumentPostCountWarp(IDocumentStore documents, List<Guid> authors) : ProjectionWarpEnvelope<PostCountQuery.Terms, int>(
    async (terms, _, scopes) =>
    {
        authors.Add(terms.AuthorId);
        await using var session = documents.QuerySession();
        return await session.Query<Post>()
            .Where(
                new IsInScope<Post>(scopes)
                    .Statement()
            ).CountAsync(post => post.AuthorId == terms.AuthorId);
    }
);
