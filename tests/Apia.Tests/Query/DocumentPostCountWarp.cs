using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Entities;
using Marten;

namespace Apia.Tests.Query;

/// <summary>
/// A warp of <see cref="PostCountQuery"/> counting the author's posts in the given Marten store, noting each author it
/// counts for in the given list.
/// </summary>
public sealed class DocumentPostCountWarp(IDocumentStore documents, List<Guid> authors) : ProjectionWarpEnvelope<PostCountQuery.Terms, int>(
    async (terms, _) =>
    {
        authors.Add(terms.AuthorId);
        await using var session = documents.QuerySession();
        return await session.Query<Post>()
            .CountAsync(post => post.AuthorId == terms.AuthorId);
    },
    scopes => scopes.Covers<Post>()
);
