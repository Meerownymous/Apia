using Apia.Query;
using Apia.Ram;
using Apia.Scope;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Scoping;
using Xunit;

namespace Apia.Tests.Scope;

/// <summary>A narrowed read behind a scope returns the caller's matches the scope includes, whichever shape the scope states its rule in.</summary>
public sealed class ScopedReadTests
{
    [Theory]
    [ClassData(typeof(AuthorScopes))]
    public async Task Entities_Matching_StreamsTheScopesEntitiesSatisfyingTheCondition(IScope<Post, Guid> scope)
    {
        var author = Guid.NewGuid();
        var memory = new RamMemory(new ExampleIdentities(), new EmptyWarps());
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(
            new Post(Guid.NewGuid(), author, "mine, liked", 7, DateTime.UnixEpoch)
        );
        await seeding.Save(
            new Post(Guid.NewGuid(), author, "mine, unliked", 1, DateTime.UnixEpoch)
        );
        await seeding.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's, liked", 9, DateTime.UnixEpoch)
        );
        await seeding.Commit();

        Assert.Equal(
            new[] { "mine, liked" },
            await new ScopedEntities<Post, Guid>(
                memory.Recall()
                    .Entities<Post>(),
                scope,
                author
            )
                .Matching(post => post.LikeCount > 3)
                .Select(post => post.Content)
                .ToListAsync()
        );
    }
}
