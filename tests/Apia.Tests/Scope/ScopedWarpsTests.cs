using System.Linq.Expressions;
using Apia.Memory;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Ram;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Query;
using Apia.Tests.Scoping;
using Xunit;

namespace Apia.Tests.Scope;

public sealed class ScopedWarpsTests
{
    [Fact]
    public async Task Result_IsTheWarpAnswer_WhenTheScopeOfWhatItReadsStatesItsCondition() =>
        Assert.Equal(
            41,
            await new ScopedWarps(
                new GivenPostCountWarp(41)
                    .AsWarps(),
                new OwnerScopes<Post>(post => post.AuthorId, Guid.NewGuid())
            ).Result(
                new PostCountQuery(Guid.NewGuid()),
                new DeterminismVerifyingMemory(new RamMemory(new ExampleBlueprint()))
                    .Recall(),
                new EmptyScopes()
            ).Match(result => result, _ => Task.FromResult(-1))
        );

    [Fact]
    public async Task Result_IsTheQueryAnswer_WhenTheWarpAsksForAnEntityWhoseScopeKeepsItsRuleOutsideTheConditionLanguage() =>
        Assert.Equal(
            0,
            await new ScopedWarps(
                new GivenPostCountWarp(41)
                    .AsWarps(),
                new AuthorScopes(Guid.NewGuid())
            ).Result(
                new PostCountQuery(Guid.NewGuid()),
                new DeterminismVerifyingMemory(new RamMemory(new ExampleBlueprint()))
                    .Recall(),
                new EmptyScopes()
            ).Match(result => result, _ => Task.FromResult(-1))
        );

    [Fact]
    public async Task Results_LeaveOutWhatTheScopeExcludes_WhenTheWarpNarrowsByIt() =>
        Assert.Empty(
            await new ScopedWarps(
                new GivenAllPostsWarp(new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow))
                    .AsWarps(),
                new OwnerScopes<Post>(post => post.AuthorId, Guid.NewGuid())
            ).Results(
                new AllPostsQuery(),
                new DeterminismVerifyingMemory(new RamMemory(new ExampleBlueprint()))
                    .Recall(),
                new EmptyScopes()
            ).Match(results => results, _ => AsyncEnumerable.Empty<Post>())
                .ToListAsync()
        );

    [Fact]
    public async Task Results_AreTheQueryAnswer_WhenTheScopeOfTheResultsKeepsItsRuleOutsideTheConditionLanguage() =>
        Assert.Empty(
            await new ScopedWarps(
                new GivenAllPostsWarp(new Post(Guid.NewGuid(), Guid.NewGuid(), "someone else's", 0, DateTime.UtcNow))
                    .AsWarps(),
                new AuthorScopes(Guid.NewGuid())
            ).Results(
                new AllPostsQuery(),
                new DeterminismVerifyingMemory(new RamMemory(new ExampleBlueprint()))
                    .Recall(),
                new EmptyScopes()
            ).Match(
                results => results,
                _ => new[] { new Post(Guid.NewGuid(), Guid.NewGuid(), "no warp", 0, DateTime.UtcNow) }
                    .ToAsyncEnumerable()
            ).ToListAsync()
        );

    [Fact]
    public async Task Results_AreTheQueryAnswer_WhenTheWarpAsksForAnEntityWhoseScopeKeepsItsRuleOutsideTheConditionLanguage() =>
        Assert.Equal(
            0,
            await new ScopedWarps(
                new BlankUserFeedWarp()
                    .AsWarps(),
                new AuthorScopes(Guid.NewGuid())
            ).Results(
                new UserFeedQuery(Guid.NewGuid(), 3),
                new DeterminismVerifyingMemory(new RamMemory(new ExampleBlueprint()))
                    .Recall(),
                new EmptyScopes()
            ).Match(results => results, _ => AsyncEnumerable.Empty<UserPostSummary>())
                .CountAsync()
        );

    [Fact]
    public async Task Results_HandTheWarpAStatementNoPostMeets_WhenTheScopeOfPostsKeepsItsRuleOutsideTheConditionLanguage()
    {
        var statements = new List<Expression<Func<Post, bool>>>();
        var author = Guid.NewGuid();
        await new ScopedWarps(
            new StatementNotingPostsWarp(statements)
                .AsWarps(),
            new AuthorScopes(author)
        ).Results(
            new AllPostsQuery(),
            new DeterminismVerifyingMemory(new RamMemory(new ExampleBlueprint()))
                .Recall(),
            new EmptyScopes()
        ).Match(results => results, _ => AsyncEnumerable.Empty<Post>())
            .ToListAsync();

        Assert.False(
            statements.Single()
                .Compile()(new Post(Guid.NewGuid(), author, "mine", 0, DateTime.UtcNow))
        );
    }

    [Fact]
    public async Task Result_IsTheWarpAnswer_WhenOneOfTwoScopesIncludesNoEntityAndTheOtherHasNoCondition() =>
        Assert.Equal(
            41,
            await new ScopedWarps(
                new GivenPostCountWarp(41)
                    .AsWarps(),
                new AuthorScopes(Guid.NewGuid())
            ).Result(
                new PostCountQuery(Guid.NewGuid()),
                new DeterminismVerifyingMemory(new RamMemory(new ExampleBlueprint()))
                    .Recall(),
                new EntityScopes<Post>(new ForbiddingScope<Post>())
            ).Match(result => result, _ => Task.FromResult(-1))
        );
}
