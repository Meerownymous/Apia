using Apia.Query;
using Apia.Ram;
using Apia.Scope;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Scoping;
using Xunit;

namespace Apia.Tests.Scope;

/// <summary>
/// What a scope lets through on a narrowed read. A scope states its rule either as a condition a
/// backend can take or as a test the process applies, and a read answers the same either way: the
/// entities satisfying the caller's condition that the scope also includes, and no others.
/// </summary>
public sealed class ScopedReadTests
{
    [Theory]
    [ClassData(typeof(AuthorScopes))]
    public async Task Vault_Matching_StreamsTheScopesEntitiesSatisfyingTheCondition(IScope<Post, Guid> scope)
    {
        var author = Guid.NewGuid();
        var memory = new RamMemory(new ExampleIdentities(), new EmptyOverrides());
        var seeding = memory.Branches().Branch();
        await seeding.Save(new Post(Guid.NewGuid(), author, "mine, liked", 7, DateTime.UnixEpoch));
        await seeding.Save(new Post(Guid.NewGuid(), author, "mine, unliked", 1, DateTime.UnixEpoch));
        await seeding.Save(new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's, liked", 9, DateTime.UnixEpoch));
        await seeding.Commit();

        Assert.Equal(
            new[] { "mine, liked" },
            await new ScopedVault<Post, Guid>(memory.Recall().Vault<Post>(), scope, author)
                .Matching(post => post.LikeCount > 3)
                .Select(post => post.Content)
                .ToListAsync());
    }
}
