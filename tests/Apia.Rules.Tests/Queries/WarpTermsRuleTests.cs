using Apia.Rules.Queries;
using Xunit;

namespace Apia.Rules.Tests.Queries;

public sealed class WarpTermsRuleTests
{
    private const string QUERY_LIBRARY =
        """
        namespace Apia.Query
        {
            public interface IAggregateQuery<T> { int Results(); }
            public interface IProjectionQuery<T> { int Result(); }
            public interface IAggregateWarp<in TTerms, T> { bool Bypasses(); }
            public interface IProjectionWarp<in TTerms, T> { bool Bypasses(); }
            public abstract class AggregateQueryEnvelope<T>() : IAggregateQuery<T> { public int Results() => 0; }
            public abstract class AggregateWarpEnvelope<TTerms, T>() : IAggregateWarp<TTerms, T> { public bool Bypasses() => false; }
            public abstract class ProjectionWarpEnvelope<TTerms, T>() : IProjectionWarp<TTerms, T> { public bool Bypasses() => false; }
        }
        public sealed class FeedQuery() : Apia.Query.AggregateQueryEnvelope<string>()
        {
            public sealed record Terms(int Limit);
        }
        public sealed class AllQuery() : Apia.Query.AggregateQueryEnvelope<string>();
        public sealed class EntitiesQuery<T>() : Apia.Query.AggregateQueryEnvelope<T>()
        {
            public sealed record Terms;
        }
        public sealed class CountQuery() : Apia.Query.IProjectionQuery<int>
        {
            public int Result() => 0;
            public sealed record Terms;
        }
        """;

    [Fact]
    public void Rule_PassesAWarpMadeForTheTermsOfAQueryOfItsResult() =>
        Assert.Empty(
            new ReportedIds(
                new WarpTermsRule(),
                QUERY_LIBRARY + "public sealed class FeedWarp() : Apia.Query.AggregateWarpEnvelope<FeedQuery.Terms, string>();"
            )
        );

    [Fact]
    public void Rule_ReportsAWarpMadeForAQuery() =>
        Assert.Contains(
            "APIA6002",
            new ReportedIds(
                new WarpTermsRule(),
                QUERY_LIBRARY + "public sealed class AllWarp() : Apia.Query.AggregateWarpEnvelope<AllQuery, string>();"
            )
        );

    [Fact]
    public void Rule_PassesAWarpMadeForTheEmptyTermsOfAQuery() =>
        Assert.Empty(
            new ReportedIds(
                new WarpTermsRule(),
                QUERY_LIBRARY + "public sealed class CountWarp() : Apia.Query.ProjectionWarpEnvelope<CountQuery.Terms, int>();"
            )
        );

    [Fact]
    public void Rule_ReportsAWarpOfAnotherResultThanItsQuery() =>
        Assert.Contains(
            "APIA6002",
            new ReportedIds(
                new WarpTermsRule(),
                QUERY_LIBRARY + "public sealed class FeedWarp() : Apia.Query.AggregateWarpEnvelope<FeedQuery.Terms, int>();"
            )
        );

    [Fact]
    public void Rule_ReportsAWarpMadeForAQueryThatDeclaresTerms() =>
        Assert.Contains(
            "APIA6002",
            new ReportedIds(
                new WarpTermsRule(),
                QUERY_LIBRARY + "public sealed class FeedWarp() : Apia.Query.AggregateWarpEnvelope<FeedQuery, string>();"
            )
        );

    [Fact]
    public void Rule_ReportsAWarpMadeForValuesOfNoQuery() =>
        Assert.Contains(
            "APIA6002",
            new ReportedIds(
                new WarpTermsRule(),
                QUERY_LIBRARY + "public sealed class LimitWarp() : Apia.Query.AggregateWarpEnvelope<int, string>();"
            )
        );

    [Fact]
    public void Rule_ReportsAProjectionWarpMadeForTheTermsOfAnAggregate() =>
        Assert.Contains(
            "APIA6002",
            new ReportedIds(
                new WarpTermsRule(),
                QUERY_LIBRARY + "public sealed class FeedWarp() : Apia.Query.ProjectionWarpEnvelope<FeedQuery.Terms, string>();"
            )
        );

    [Fact]
    public void Rule_PassesTheEnvelopeOfEveryWarp() =>
        Assert.Empty(
            new ReportedIds(new WarpTermsRule(), QUERY_LIBRARY)
        );

    [Fact]
    public void Rule_ReportsAWarpThatLeavesItsTermsOpen() =>
        Assert.Contains(
            "APIA6002",
            new ReportedIds(
                new WarpTermsRule(),
                QUERY_LIBRARY + "public sealed class AnyWarp<TTerms>() : Apia.Query.AggregateWarpEnvelope<TTerms, string>();"
            )
        );

    [Fact]
    public void Rule_PassesAnAbstractWarpThatLeavesItsTermsOpen() =>
        Assert.Empty(
            new ReportedIds(
                new WarpTermsRule(),
                QUERY_LIBRARY + "public abstract class StringWarp<TTerms>() : Apia.Query.AggregateWarpEnvelope<TTerms, string>();"
            )
        );

    [Fact]
    public void Rule_ReportsAWarpMadeOfAnAbstractWarpThatLeavesItsTermsOpen() =>
        Assert.Contains(
            "APIA6002",
            new ReportedIds(
                new WarpTermsRule(),
                QUERY_LIBRARY +
                "public abstract class StringWarp<TTerms>() : Apia.Query.AggregateWarpEnvelope<TTerms, string>();" +
                "public sealed class LimitWarp() : StringWarp<int>();"
            )
        );

    [Fact]
    public void Rule_PassesAGenericWarpMadeForTheTermsOfAGenericQuery() =>
        Assert.Empty(
            new ReportedIds(
                new WarpTermsRule(),
                QUERY_LIBRARY + "public sealed class EntitiesWarp<T>() : Apia.Query.AggregateWarpEnvelope<EntitiesQuery<T>.Terms, T>();"
            )
        );
}
