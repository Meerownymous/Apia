namespace Apia.Snippers.Tests.Modelling;

/// <summary>Snippet with a warp, and the parts of Apia it uses.</summary>
public sealed class RecallWarpSnippet(string warp) : ISnippet
{
    public string Code() =>
        $$"""
        namespace Apia.Memory { public interface IRecall { int Count(); } }
        namespace Apia.Memory.Scope { public interface IScopes { int Count(); } }
        namespace Apia.Query
        {
            using System;
            using Apia.Memory;
            using Apia.Memory.Scope;
            public interface IAggregateWarp<in TTerms, T> { T Results(TTerms terms, IRecall recall, IScopes scopes); }
            public interface IProjectionWarp<in TTerms, T> { T Result(TTerms terms, IRecall recall, IScopes scopes); }
            public abstract class AggregateWarpEnvelope<TTerms, T>(Func<TTerms, IRecall, IScopes, T> results)
                : IAggregateWarp<TTerms, T>
            {
                public T Results(TTerms terms, IRecall recall, IScopes scopes) => results(terms, recall, scopes);
            }
            public abstract class ProjectionWarpEnvelope<TTerms, T>(Func<TTerms, IRecall, IScopes, T> result)
                : IProjectionWarp<TTerms, T>
            {
                public T Result(TTerms terms, IRecall recall, IScopes scopes) => result(terms, recall, scopes);
            }
        }
        {{warp}}
        """;
}
