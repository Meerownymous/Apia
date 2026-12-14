using Apia.Memory.Entities;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Ram;
using Apia.Tests.Identity;
using Apia.Tests.Scoping;
using Xunit;

namespace Apia.Tests.Query;

/// <summary>A query asked with terms hands them to a warp made for them, and to no other.</summary>
public sealed class TermedQueryTests
{
    [Fact]
    public async Task Results_HandTheWarpTheValuesTheQueryAsksWith()
    {
        var userId = Guid.NewGuid();
        Assert.Equal(
            [userId.ToString(), userId.ToString(), userId.ToString()],
            await new UserFeedQuery(userId, 3)
                .Results(
                    new BlankUserFeedWarp(),
                    new RamMemory(new ExampleBlueprint())
                        .Recall(),
                    new AlwaysTrue<UserPostSummary>()
                ).Match(
                    results => results,
                    _ => AsyncEnumerable.Empty<UserPostSummary>()
                ).Select(summary => summary.AuthorName)
                .ToArrayAsync()
        );
    }

    [Fact]
    public async Task Result_IsTheAnswerOfTheWarpMadeForItsTerms() =>
        Assert.Equal(
            41,
            await new PostCountQuery(Guid.NewGuid())
                .Result(
                    new GivenPostCountWarp(41),
                    new RamMemory(new ExampleBlueprint())
                        .Recall()
                ).Match(
                    result => result,
                    _ => Task.FromResult(-1)
                )
        );

    [Fact]
    public void Result_IsNone_ForAWarpMadeForOtherTerms() =>
        Assert.True(
            new PostCountQuery(Guid.NewGuid())
                .Result(
                    new GivenMeasurementCountWarp(41),
                    new RamMemory(new ExampleBlueprint())
                        .Recall()
                ).Match(_ => false, _ => true)
        );

    [Fact]
    public void Bypasses_IsFalse_ForAWarpMadeForOtherTerms() =>
        Assert.False(
            new PostCountQuery(Guid.NewGuid())
                .Bypasses(
                    new GivenMeasurementCountWarp(41),
                    new EmptyScopes()
                        .With(
                            new AuthorScope(Guid.NewGuid())
                        )
                )
        );

    [Fact]
    public void Result_IsNone_ForAQueryMadeOfAFunction() =>
        Assert.True(
            new AsProjectionQuery<int>(_ => Task.FromResult(0))
                .Result(
                    new GivenMeasurementCountWarp(41),
                    new RamMemory(new ExampleBlueprint())
                        .Recall()
                ).Match(_ => false, _ => true)
        );
}
