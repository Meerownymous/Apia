namespace Apia.Rules.Tests.Queries;

/// <summary>A warp beside some queries and the interfaces and envelopes of Apia that it uses.</summary>
public sealed class WarpSnippet(string warp) : ISnippet
{
    /// <summary>The queries and the interfaces and envelopes of Apia, without a warp.</summary>
    public WarpSnippet() : this(string.Empty) { }

    public string Code() =>
        $$"""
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
        {{warp}}
        """;
}
