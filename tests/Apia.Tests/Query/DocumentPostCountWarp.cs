using Apia.Memory.Scope;
using Apia.Tests.Entities;
using Marten;

namespace Apia.Tests.Query;

/// <summary>
/// A warp of <see cref="PostCountQuery"/> counting the author's posts in the given Marten store, noting each author it
/// counts for in the given list.
/// </summary>
public sealed class DocumentPostCountWarp(IDocumentStore documents, List<Guid> authors) : PostCountQuery.WarpEnvelope(
    async (authorId, _) =>
    {
        authors.Add(authorId);
        await using var session = documents.QuerySession();
        return await session.Query<Post>()
            .CountAsync(post => post.AuthorId == authorId);
    },
    scopes => scopes.Covers<Post>()
);
