using Apia.Memory;
using Apia.Query;
using OneOf;

namespace Apia.Memory.Scope;

/// <summary>The given query, which sees only what the scopes include, through its warp too.</summary>
public sealed class ScopedAggregateQuery<T>(IAggregateQuery<T> query, IScopes scopes) : IAggregateQuery<T>
{
    public IAsyncEnumerable<T> Results(IRecall recall) =>
        query.Results(
            new ScopedRecall(recall, scopes)
        );

    public OneOf<IAsyncEnumerable<T>, None> Results<TTerms>(
        IAggregateWarp<TTerms, T> warp,
        IRecall recall,
        IScopes precedingScopes
    ) =>
        new ScopedWarps(
            new EmptyWarps()
                .With(warp),
            scopes
        ).Results(
            query,
            new ScopedRecall(recall, scopes),
            precedingScopes
        );

    public override string ToString() => $"{query}";
}
