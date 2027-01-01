using Apia.Snippers.Queries;
using Snippers.Boilerplate.Testing;
using Xunit;

namespace Apia.Snippers.Tests.Queries;

public sealed class WarpTermsRuleTests
{
    [Fact]
    public void Rule_PassesAWarpMadeForTheTermsOfAQueryOfItsResult() =>
        Assert.Empty(
            new ReportedIds(
                new WarpTermsRule(),
                new WarpSnippet(
                    "public sealed class FeedWarp() : Apia.Query.AggregateWarpEnvelope<FeedQuery.Terms, string>();"
                ).Code()
            )
        );

    [Fact]
    public void Rule_ReportsAWarpMadeForAQuery() =>
        Assert.Contains(
            "APIA6002_WarpTerms",
            new ReportedIds(
                new WarpTermsRule(),
                new WarpSnippet("public sealed class AllWarp() : Apia.Query.AggregateWarpEnvelope<AllQuery, string>();")
                    .Code()
            )
        );

    [Fact]
    public void Rule_PassesAWarpMadeForTheEmptyTermsOfAQuery() =>
        Assert.Empty(
            new ReportedIds(
                new WarpTermsRule(),
                new WarpSnippet(
                    "public sealed class CountWarp() : Apia.Query.ProjectionWarpEnvelope<CountQuery.Terms, int>();"
                ).Code()
            )
        );

    [Fact]
    public void Rule_ReportsAWarpOfAnotherResultThanItsQuery() =>
        Assert.Contains(
            "APIA6002_WarpTerms",
            new ReportedIds(
                new WarpTermsRule(),
                new WarpSnippet(
                    "public sealed class FeedWarp() : Apia.Query.AggregateWarpEnvelope<FeedQuery.Terms, int>();"
                ).Code()
            )
        );

    [Fact]
    public void Rule_ReportsAWarpMadeForAQueryThatDeclaresTerms() =>
        Assert.Contains(
            "APIA6002_WarpTerms",
            new ReportedIds(
                new WarpTermsRule(),
                new WarpSnippet(
                    "public sealed class FeedWarp() : Apia.Query.AggregateWarpEnvelope<FeedQuery, string>();"
                ).Code()
            )
        );

    [Fact]
    public void Rule_ReportsAWarpMadeForValuesOfNoQuery() =>
        Assert.Contains(
            "APIA6002_WarpTerms",
            new ReportedIds(
                new WarpTermsRule(),
                new WarpSnippet("public sealed class LimitWarp() : Apia.Query.AggregateWarpEnvelope<int, string>();")
                    .Code()
            )
        );

    [Fact]
    public void Rule_ReportsAProjectionWarpMadeForTheTermsOfAnAggregate() =>
        Assert.Contains(
            "APIA6002_WarpTerms",
            new ReportedIds(
                new WarpTermsRule(),
                new WarpSnippet(
                    "public sealed class FeedWarp() : Apia.Query.ProjectionWarpEnvelope<FeedQuery.Terms, string>();"
                ).Code()
            )
        );

    [Fact]
    public void Rule_PassesTheEnvelopeOfEveryWarp() =>
        Assert.Empty(
            new ReportedIds(
                new WarpTermsRule(),
                new WarpSnippet()
                    .Code()
            )
        );

    [Fact]
    public void Rule_ReportsAWarpThatLeavesItsTermsOpen() =>
        Assert.Contains(
            "APIA6002_WarpTerms",
            new ReportedIds(
                new WarpTermsRule(),
                new WarpSnippet(
                    "public sealed class AnyWarp<TTerms>() : Apia.Query.AggregateWarpEnvelope<TTerms, string>();"
                ).Code()
            )
        );

    [Fact]
    public void Rule_PassesAnAbstractWarpThatLeavesItsTermsOpen() =>
        Assert.Empty(
            new ReportedIds(
                new WarpTermsRule(),
                new WarpSnippet(
                    "public abstract class StringWarp<TTerms>() : Apia.Query.AggregateWarpEnvelope<TTerms, string>();"
                ).Code()
            )
        );

    [Fact]
    public void Rule_ReportsAWarpMadeOfAnAbstractWarpThatLeavesItsTermsOpen() =>
        Assert.Contains(
            "APIA6002_WarpTerms",
            new ReportedIds(
                new WarpTermsRule(),
                new WarpSnippet(
                    "public abstract class StringWarp<TTerms>() : Apia.Query.AggregateWarpEnvelope<TTerms, string>();" +
                    "public sealed class LimitWarp() : StringWarp<int>();"
                ).Code()
            )
        );

    [Fact]
    public void Rule_PassesAGenericWarpMadeForTheTermsOfAGenericQuery() =>
        Assert.Empty(
            new ReportedIds(
                new WarpTermsRule(),
                new WarpSnippet(
                    "public sealed class EntitiesWarp<T>() : "
                    + "Apia.Query.AggregateWarpEnvelope<EntitiesQuery<T>.Terms, T>();"
                ).Code()
            )
        );

    [Fact]
    public void Rule_PassesAWarpMadeForAQueryWithoutValues() =>
        Assert.Empty(
            new ReportedIds(
                new WarpTermsRule(),
                new WarpSnippet(
                    "public sealed class AllWarp() : Apia.Query.AggregateWarpEnvelope<Apia.Query.NoTerms<AllQuery>, string>();"
                ).Code()
            )
        );

    [Theory]
    [InlineData("AggregateWarpEnvelope<Apia.Query.NoTerms<AllQuery>, int>")]
    [InlineData("ProjectionWarpEnvelope<Apia.Query.NoTerms<AllQuery>, string>")]
    [InlineData("AggregateWarpEnvelope<Apia.Query.NoTerms<FeedQuery>, string>")]
    [InlineData("AggregateWarpEnvelope<Apia.Query.NoTerms<string>, string>")]
    public void Rule_ReportsNoTermsThatNoQueryOfTheWarpHas(string envelope) =>
        Assert.Contains(
            "APIA6002_WarpTerms",
            new ReportedIds(
                new WarpTermsRule(),
                new WarpSnippet($"public sealed class AllWarp() : Apia.Query.{envelope}();")
                    .Code()
            )
        );
}
