using Apia;
using Apia.Indexes;
using Apia.Memory;
using Apia.Memory.Blueprint;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Scope;
using Apia.Postgres;
using Apia.Query;
using Marten;

namespace Comparison;

/// <summary>The posts in a memory of Apia, whose counts are answered by warps.</summary>
public sealed class ApiaPosts(string connection) : IPosts
{
    private readonly IMemory memory =
        new PostgresMemory(
            connection,
            "apia",
            documents =>
                new EmptyWarps()
                    .With(new PostCountWarp(documents))
                    .With(new AuthorPostCountWarp(documents)),
            new EntityBlueprint<Post>(
                post => post.PostId,
                new EntityIndexes<Post>(post => post.AuthorId)
            )
        );

    public async Task<Post> Post(Guid postId) =>
        (await memory.Entities<Post>().Entity(postId))
            .Match(post => post, _ => throw new InvalidOperationException($"No post {postId}"));

    public Task<bool> Save(Post post) => SaveAll([post]);

    public async Task<bool> Like(Guid postId)
    {
        var branch = memory.NewBranch();
        var post =
            (await branch.Entities<Post>().Entity(postId))
                .Match(found => found, _ => throw new InvalidOperationException($"No post {postId}"));
        await branch.Save(post with { LikeCount = post.LikeCount + 1 });
        return (await branch.Commit()).Value is Committed;
    }

    public Task<int> Count() => memory.Recall().Projection(new PostCountQuery());

    public Task<int> CountOf(Guid authorId) => memory.Recall().Projection(new AuthorPostCountQuery(authorId));

    /// <summary>Saves the posts in one commit.</summary>
    public async Task<bool> SaveAll(IEnumerable<Post> posts)
    {
        var branch = memory.NewBranch();
        foreach (var post in posts)
            await branch.Save(post);
        return (await branch.Commit()).Value is Committed;
    }

    private sealed class PostCountQuery() : ProjectionQueryEnvelope<int>(
        new TermedProjectionQuery<PostCountQuery.Terms, int>(
            new Terms(),
            async (_, recall) => await recall.Entities<Post>().All().CountAsync()
        )
    )
    {
        public sealed record Terms;
    }

    private sealed class AuthorPostCountQuery(Guid authorId) : ProjectionQueryEnvelope<int>(
        new TermedProjectionQuery<AuthorPostCountQuery.Terms, int>(
            new Terms(authorId),
            async (terms, recall) =>
                await recall.Entities<Post>().Matching(post => post.AuthorId == terms.AuthorId).CountAsync()
        )
    )
    {
        public sealed record Terms(Guid AuthorId);
    }

    private sealed class PostCountWarp(IDocumentStore documents) : ProjectionWarpEnvelope<PostCountQuery.Terms, int>(
        async (_, _, scopes) =>
        {
            await using var session = documents.QuerySession();
            return await session.Query<Post>().Where(new IsInScope<Post>(scopes).Statement()).CountAsync();
        }
    );

    private sealed class AuthorPostCountWarp(IDocumentStore documents)
        : ProjectionWarpEnvelope<AuthorPostCountQuery.Terms, int>(
            async (terms, _, scopes) =>
            {
                await using var session = documents.QuerySession();
                return await session.Query<Post>()
                    .Where(new IsInScope<Post>(scopes).Statement())
                    .CountAsync(post => post.AuthorId == terms.AuthorId);
            }
        );
}
