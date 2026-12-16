using Apia.Memory;
using Apia.Memory.Scope;
using Apia.Memory.Store;
using Apia.Query;
using Apia.Ram;
using Apia.Test.Shared;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Scoping;
using Apia.Tests.Query;
using Xunit;

namespace Apia.Tests.Scope;

/// <summary>A memory scoped by itself keeps to the scopes, and so do its warps.</summary>
public sealed class MemoryScopedTests
{
    [Fact]
    public async Task Projection_IsTheWarpAnswer_WhenTheMemoryThatHoldsTheWarpIsScoped() =>
        Assert.Equal(
            41,
            await new RamMemory(
                new EmptyWarps()
                    .With(
                        new GivenPostCountWarp(41)
                    ),
                new ExampleBlueprint()
            ).Scoped(
                new EmptyScopes()
                    .With(
                        new OwnerScope<Post>(post => post.AuthorId, Guid.NewGuid())
                    )
            ).Recall()
                .Projection(
                    new PostCountQuery(Guid.NewGuid())
                )
        );

    [Fact]
    public async Task Projection_IsTheQueryAnswer_WhenAScopeOfTheScopedMemoryStatesNoCondition() =>
        Assert.Equal(
            0,
            await new RamMemory(
                new EmptyWarps()
                    .With(
                        new GivenPostCountWarp(41)
                    ),
                new ExampleBlueprint()
            ).Scoped(
                new EmptyScopes()
                    .With(
                        new AuthorScope(Guid.NewGuid())
                    )
            ).Recall()
                .Projection(
                    new PostCountQuery(Guid.NewGuid())
                )
        );

    [Fact]
    public async Task Entity_IsNotFound_WhenItLiesOutsideTheScopes()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow);
        var branch = memory.NewBranch();
        await branch.Save(post);
        await branch.Commit();
        Assert.True(
            await memory.Scoped(
                new EmptyScopes()
                    .With(
                        new OwnerScope<Post>(each => each.AuthorId, Guid.NewGuid())
                    )
            ).Entities<Post>()
                .Entity(post.PostId)
                .Match(_ => false, notFound => true)
        );
    }

    [Fact]
    public async Task Save_Throws_WhenTheScopesForbidIt() => await
        Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            new RamMemory(new ExampleBlueprint())
                .Scoped(
                    new EmptyScopes()
                        .With(
                            new OwnerScope<Post>(post => post.AuthorId, Guid.NewGuid())
                        )
                ).NewBranch()
                .Save(
                    new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
                )
        );

    [Fact]
    public async Task Entity_IsNotFound_WhenTheSecondOfTwoScopingsExcludesIt()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "hers", 0, DateTime.UtcNow);
        var branch = memory.NewBranch();
        await branch.Save(post);
        await branch.Commit();
        Assert.True(
            await memory.Scoped(
                new EmptyScopes()
                    .With(
                        new OwnerScope<Post>(each => each.AuthorId, post.AuthorId)
                    )
            ).Scoped(
                new EmptyScopes()
                    .With(
                        new OwnerScope<Post>(each => each.AuthorId, Guid.NewGuid())
                    )
            ).Entities<Post>()
                .Entity(post.PostId)
                .Match(_ => false, notFound => true)
        );
    }
}
