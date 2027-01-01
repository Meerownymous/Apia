using Apia.Snippers.Queries;
using Snippers.Boilerplate.Testing;
using Xunit;

namespace Apia.Snippers.Tests.Queries;

public sealed class TermsRuleTests
{
    [Fact]
    public void Rule_PassesTheTermsTheQueryDeclares() =>
        Assert.Empty(
            new ReportedIds(
                new TermsRule(),
                new QuerySnippet(
                    """
                    public sealed class FeedQuery(int limit)
                        : Apia.Query.AggregateQueryEnvelope<string>(new Apia.Query.TermedAggregateQuery<FeedQuery.Terms, string>(new Terms(limit)))
                    {
                        public sealed record Terms(int Limit);
                    }
                    """
                ).Code()
            )
        );

    [Fact]
    public void Rule_ReportsTermsThatStandOutsideTheQuery() =>
        Assert.Contains(
            "APIA6001_ForeignTerms",
            new ReportedIds(
                new TermsRule(),
                new QuerySnippet(
                    """
                    public sealed record Terms(int Limit);
                    public sealed class FeedQuery(int limit)
                        : Apia.Query.AggregateQueryEnvelope<string>(new Apia.Query.TermedAggregateQuery<Terms, string>(new Terms(limit)));
                    """
                ).Code()
            )
        );

    [Fact]
    public void Rule_ReportsTheTermsOfAnotherQuery() =>
        Assert.Contains(
            "APIA6001_ForeignTerms",
            new ReportedIds(
                new TermsRule(),
                new QuerySnippet(
                    """
                    public sealed class FeedQuery(int limit)
                        : Apia.Query.AggregateQueryEnvelope<string>(new Apia.Query.TermedAggregateQuery<FeedQuery.Terms, string>(new Terms(limit)))
                    {
                        public sealed record Terms(int Limit);
                    }
                    public sealed class CountQuery(int limit)
                        : Apia.Query.ProjectionQueryEnvelope<int>(new Apia.Query.TermedProjectionQuery<FeedQuery.Terms, int>(new FeedQuery.Terms(limit)));
                    """
                ).Code()
            )
        );

    [Fact]
    public void Rule_ReportsTermsUnderAnotherName() =>
        Assert.Contains(
            "APIA6001_ForeignTerms",
            new ReportedIds(
                new TermsRule(),
                new QuerySnippet(
                    """
                    public sealed class FeedQuery(int limit)
                        : Apia.Query.AggregateQueryEnvelope<string>(new Apia.Query.TermedAggregateQuery<FeedQuery.Asked, string>(new Asked(limit)))
                    {
                        public sealed record Asked(int Limit);
                    }
                    """
                ).Code()
            )
        );

    [Fact]
    public void Rule_ReportsTermsThatAreNoRecord() =>
        Assert.Contains(
            "APIA6001_ForeignTerms",
            new ReportedIds(
                new TermsRule(),
                new QuerySnippet(
                    """
                    public sealed class CountQuery(int limit)
                        : Apia.Query.ProjectionQueryEnvelope<int>(new Apia.Query.TermedProjectionQuery<int, int>(limit));
                    """
                ).Code()
            )
        );

    [Fact]
    public void Rule_ReportsTermsTheQueryNeverHands() =>
        Assert.Contains(
            "APIA6003_UnhandedTerms",
            new ReportedIds(
                new TermsRule(),
                new QuerySnippet(
                    """
                    public sealed class CountQuery() : Apia.Query.ProjectionQueryEnvelope<int>(new CountQuery.Counted())
                    {
                        public sealed record Terms(int Limit);
                        private sealed class Counted : Apia.Query.IProjectionQuery<int> { public int Result() => 0; }
                    }
                    """
                ).Code()
            )
        );

    [Fact]
    public void Rule_PassesEmptyTermsTheQueryHands() =>
        Assert.Empty(
            new ReportedIds(
                new TermsRule(),
                new QuerySnippet(
                    """
                    public sealed class CountQuery()
                        : Apia.Query.ProjectionQueryEnvelope<int>(new Apia.Query.TermedProjectionQuery<CountQuery.Terms, int>(new Terms()))
                    {
                        public sealed record Terms;
                    }
                    """
                ).Code()
            )
        );

    [Theory]
    [InlineData("public sealed class AllQuery() : Apia.Query.AggregateQueryEnvelope<string>(new Apia.Query.UntermedAggregateQuery<AllQuery, string>());")]
    [InlineData("public sealed class CountQuery() : Apia.Query.ProjectionQueryEnvelope<int>(new Apia.Query.UntermedProjectionQuery<CountQuery, int>());")]
    [InlineData("public sealed class EntitiesQuery<T>() : Apia.Query.AggregateQueryEnvelope<T>(new Apia.Query.UntermedAggregateQuery<EntitiesQuery<T>, T>());")]
    [InlineData("public sealed class NamedQuery<TQuery>() : Apia.Query.AggregateQueryEnvelope<string>(new Apia.Query.TermedAggregateQuery<Apia.Query.NoTerms<TQuery>, string>(new()));")]
    public void Rule_PassesAQueryThatNamesItself(string query) =>
        Assert.Empty(
            new ReportedIds(
                new TermsRule(),
                new QuerySnippet(query)
                    .Code()
            )
        );

    [Theory]
    [InlineData("new Apia.Query.UntermedAggregateQuery<OtherQuery, string>()")]
    [InlineData("new Apia.Query.TermedAggregateQuery<Apia.Query.NoTerms<OtherQuery>, string>(new())")]
    public void Rule_ReportsAQueryThatNamesAnother(string made) =>
        Assert.Contains(
            "APIA6001_ForeignTerms",
            new ReportedIds(
                new TermsRule(),
                new QuerySnippet(
                    $"""
                    public sealed class OtherQuery;
                    public sealed class AllQuery() : Apia.Query.AggregateQueryEnvelope<string>({made});
                    """
                ).Code()
            )
        );
}
