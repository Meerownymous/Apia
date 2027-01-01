namespace Apia.Snippers.Tests.Queries;

/// <summary>Snippet with a query and the parts of Apia it uses.</summary>
public sealed class QuerySnippet(string query) : ISnippet
{
    public string Code() =>
        $$"""
        namespace Apia.Query
        {
            public interface IAggregateQuery<T> { int Results(); }
            public interface IProjectionQuery<T> { int Result(); }
            public sealed class TermedAggregateQuery<TTerms, T>(TTerms terms) : IAggregateQuery<T> { public int Results() => 0; }
            public sealed class TermedProjectionQuery<TTerms, T>(TTerms terms) : IProjectionQuery<T> { public int Result() => 0; }
            public sealed record NoTerms<TQuery>;
            public sealed class UntermedAggregateQuery<TQuery, T>() : IAggregateQuery<T> { public int Results() => 0; }
            public sealed class UntermedProjectionQuery<TQuery, T>() : IProjectionQuery<T> { public int Result() => 0; }
            public abstract class AggregateQueryEnvelope<T>(IAggregateQuery<T> inner) : IAggregateQuery<T> { public int Results() => inner.Results(); }
            public abstract class ProjectionQueryEnvelope<T>(IProjectionQuery<T> inner) : IProjectionQuery<T> { public int Result() => inner.Result(); }
        }
        {{query}}
        """;
}
