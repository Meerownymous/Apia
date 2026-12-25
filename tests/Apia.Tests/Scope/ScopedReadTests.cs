using Apia.Memory;
using Apia.Query;
using Apia.Ram;
using Apia.Memory.Scope;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Scoping;
using Xunit;

namespace Apia.Tests.Scope;

/// <summary>Tests that a read with conditions gives only entities in the scope.</summary>
// A scope may state its rule as a condition or as a function.
public sealed class ScopedReadTests
{
    [Theory]
    [ClassData(typeof(AuthorScopeBundle))]
    public async Task Entities_Matching_StreamsTheScopesEntitiesSatisfyingTheCondition(
        Func<Guid, IScope<Post>> authorIdAsScope
    )
    {
        var author = Guid.NewGuid();
        var memory = new DeterminismVerifyingMemory(
            new RamMemory(new ExampleBlueprint())
        );
        var seedingBranch = memory.NewBranch();
        await seedingBranch.Save(
            new Post(Guid.NewGuid(), author, "mine, liked", 7, DateTime.UnixEpoch)
        );
        await seedingBranch.Save(
            new Post(Guid.NewGuid(), author, "mine, unliked", 1, DateTime.UnixEpoch)
        );
        await seedingBranch.Save(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's, liked", 9, DateTime.UnixEpoch)
        );
        await seedingBranch.Commit();

        Assert.Equal(
            new[] { "mine, liked" },
            await new ScopedEntities<Post>(
                memory.Recall()
                    .Entities<Post>(),
                authorIdAsScope(author)
            ).Matching(post => post.LikeCount > 3)
                .Select(post => post.Content)
                .ToListAsync()
        );
    }
}
