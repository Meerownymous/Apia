using Apia.Modelling;
using Xunit;

namespace Apia.Snippers.Tests.Modelling;

public sealed class WarpRecallRuleTests
{
    [Theory]
    [InlineData("Aggregate")]
    [InlineData("Projection")]
    public void Rule_ReportsAWarpThatUsesItsRecall(string kind) =>
        Assert.Equal(
            ["APIA7003_WarpRecall"],
            new ReportedIds(
                new WarpRecallRule(),
                new RecallWarpSnippet(
                    $"public sealed class CountWarp() : Apia.Query.{kind}WarpEnvelope<string, int>((_, recall, _) => recall.Count());"
                )
            )
        );

    [Theory]
    [InlineData("Aggregate")]
    [InlineData("Projection")]
    public void Rule_PassesAWarpThatLeavesItsRecallUnused(string kind) =>
        Assert.Empty(
            new ReportedIds(
                new WarpRecallRule(),
                new RecallWarpSnippet(
                    $"public sealed class CountWarp() : Apia.Query.{kind}WarpEnvelope<string, int>((terms, _, scopes) => scopes.Count());"
                )
            )
        );

    [Fact]
    public void Rule_ReportsAWarpThatUsesItsRecallTwice_Once() =>
        Assert.Single(
            new ReportedIds(
                new WarpRecallRule(),
                new RecallWarpSnippet(
                    """
                    public sealed class CountWarp()
                        : Apia.Query.ProjectionWarpEnvelope<string, int>((_, recall, _) => recall.Count() + recall.Count());
                    """
                )
            )
        );

    [Fact]
    public void Rule_ReportsAWarpWhoseFunctionIsAMethodThatUsesItsRecall() =>
        Assert.Equal(
            ["APIA7003_WarpRecall"],
            new ReportedIds(
                new WarpRecallRule(),
                new RecallWarpSnippet(
                    """
                    public sealed class CountWarp() : Apia.Query.ProjectionWarpEnvelope<string, int>(Count)
                    {
                        private static int Count(string terms, Apia.Memory.IRecall recall, Apia.Memory.Scope.IScopes scopes) =>
                            recall.Count();
                    }
                    """
                )
            )
        );

    [Fact]
    public void Rule_ReportsAWarpWithoutAnEnvelopeThatUsesItsRecall() =>
        Assert.Equal(
            ["APIA7003_WarpRecall"],
            new ReportedIds(
                new WarpRecallRule(),
                new RecallWarpSnippet(
                    """
                    public sealed class CountWarp : Apia.Query.IProjectionWarp<string, int>
                    {
                        public int Result(string terms, Apia.Memory.IRecall recall, Apia.Memory.Scope.IScopes scopes) =>
                            recall.Count();
                    }
                    """
                )
            )
        );

    [Fact]
    public void Rule_ReportsAnAbstractWarpThatUsesItsRecall() =>
        Assert.Equal(
            ["APIA7003_WarpRecall"],
            new ReportedIds(
                new WarpRecallRule(),
                new RecallWarpSnippet(
                    """
                    public abstract class CountWarp<TTerms>()
                        : Apia.Query.ProjectionWarpEnvelope<TTerms, int>((_, recall, _) => recall.Count());
                    public sealed class TextCountWarp() : CountWarp<string>;
                    """
                )
            )
        );

    [Fact]
    public void Rule_ReportsAWarpThatHandsItsRecallToAFunction() =>
        Assert.Equal(
            ["APIA7003_WarpRecall"],
            new ReportedIds(
                new WarpRecallRule(),
                new RecallWarpSnippet(
                    """
                    public sealed class CountWarp(System.Func<Apia.Memory.IRecall, int> count)
                        : Apia.Query.ProjectionWarpEnvelope<string, int>((_, recall, _) => count(recall));
                    """
                )
            )
        );

    [Fact]
    public void Rule_PassesARecallInAClassThatIsNoWarp() =>
        Assert.Empty(
            new ReportedIds(
                new WarpRecallRule(),
                new RecallWarpSnippet(
                    """
                    public sealed class Count
                    {
                        public int Of(Apia.Memory.IRecall recall, Apia.Memory.Scope.IScopes scopes) => recall.Count();
                    }
                    """
                )
            )
        );
}
