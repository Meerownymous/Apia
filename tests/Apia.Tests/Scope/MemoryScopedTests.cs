using System.Linq.Expressions;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Scope;
using Apia.Memory.Store;
using Apia.Query;
using Apia.Ram;
using Apia.Test.Shared;
using Apia.Tests.Backend;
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

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Projection_IsTheWarpAnswer_WhenAMemoryBuiltFromARunningBranchIsScoped(IFreshMemories memories) =>
        Assert.Equal(
            41,
            await RunningBranchMemory(
                memories.Memory(
                    new EmptyWarps()
                        .With(
                            new GivenPostCountWarp(41)
                        )
                )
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

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Aggregate_GivesTheWarpAStatementNoPostMeets_WhenAMemoryBuiltFromARunningBranchIsScopedWithoutACondition(
        IFreshMemories memories
    )
    {
        var statements = new List<Expression<Func<Post, bool>>>();
        var author = Guid.NewGuid();
        await RunningBranchMemory(
            memories.Memory(
                new EmptyWarps()
                    .With(
                        new StatementNotingAllPostsWarp(statements)
                    )
            )
        ).Scoped(
            new EmptyScopes()
                .With(
                    new AuthorScope(author)
                )
        ).Aggregate(new AllPostsQuery())
            .ToListAsync();

        var mine = new Post(Guid.NewGuid(), author, "mine", 0, DateTime.UtcNow);

        Assert.Equal(
            [false],
            statements.Select(statement => statement.Compile()(mine))
                .Distinct()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Aggregate_GivesTheWarpTheConstantTrue_WhenTwoScopingsIncludeEveryPost(IFreshMemories memories)
    {
        var statements = new List<Expression<Func<Post, bool>>>();
        await memories.Memory(
            new EmptyWarps()
                .With(
                    new StatementNotingAllPostsWarp(statements)
                )
        ).Scoped(
            new EmptyScopes()
                .With(
                    new UnrestrictedScope<Post>()
                )
        ).Scoped(
            new EmptyScopes()
                .With(
                    new UnrestrictedScope<Post>()
                )
        ).Aggregate(new AllPostsQuery())
            .ToListAsync();

        Assert.All(
            statements,
            statement => Assert.True(statement.Body is ConstantExpression { Value: true })
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Aggregate_LeavesOutEveryPostOneOfTwoScopingsExcludes_WhenTheWarpAnswersWithIt(IFreshMemories memories)
    {
        var author = Guid.NewGuid();
        var chosen = new Post(Guid.NewGuid(), author, "mine, chosen", 0, DateTime.UtcNow);
        Assert.Equal(
            ["mine, chosen"],
            await memories.Memory(
                new EmptyWarps()
                    .With(
                        new GivenAllPostsWarp(
                            chosen,
                            new Post(Guid.NewGuid(), author, "mine", 0, DateTime.UtcNow),
                            new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow)
                        )
                    )
            ).Scoped(
                new EmptyScopes()
                    .With(
                        new OwnerScope<Post>(post => post.AuthorId, author)
                    )
            ).Scoped(
                new EmptyScopes()
                    .With(
                        new OwnerScope<Post>(post => post.PostId, chosen.PostId)
                    )
            ).Aggregate(new AllPostsQuery())
                .Select(post => post.Content)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Aggregate_LeavesOutAPostTheSecondOfTwoScopingsExcludes_WhenAMemoryBuiltFromARunningBranchIsScoped(
        IFreshMemories memories
    )
    {
        var author = Guid.NewGuid();
        var chosen = new Post(Guid.NewGuid(), author, "mine, chosen", 0, DateTime.UtcNow);
        Assert.Equal(
            ["mine, chosen"],
            await RunningBranchMemory(
                memories.Memory(
                    new EmptyWarps()
                        .With(
                            new GivenAllPostsWarp(
                                chosen,
                                new Post(Guid.NewGuid(), author, "mine", 0, DateTime.UtcNow)
                            )
                        )
                )
            ).Scoped(
                new EmptyScopes()
                    .With(
                        new OwnerScope<Post>(post => post.AuthorId, author)
                    )
            ).Scoped(
                new EmptyScopes()
                    .With(
                        new OwnerScope<Post>(post => post.PostId, chosen.PostId)
                    )
            ).Aggregate(new AllPostsQuery())
                .Select(post => post.Content)
                .ToListAsync()
        );
    }

    /// <summary>A memory built from a running branch of the given memory, which recalls through that memory.</summary>
    private static IMemory RunningBranchMemory(IMemory memory) =>
        new AsMemory(
            memory.Recall(),
            new AsMemorizing(memory.NewBranch())
        );
}
