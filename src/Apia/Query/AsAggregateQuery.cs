using Apia.Memory;
using Apia.Memory.Entities;
using Apia.Memory.Scope;
using OneOf;

namespace Apia.Query;

/// <summary>An aggregate query that answers as the given function does and hands no terms to a warp.</summary>
public sealed class AsAggregateQuery<T>(Func<IRecall, IAsyncEnumerable<T>> recallAsResults) : IAggregateQuery<T>
{
    public IAsyncEnumerable<T> Results(IRecall recall) => recallAsResults(recall);

    public OneOf<IAsyncEnumerable<T>, None> Results<TTerms>(
        IAggregateWarp<TTerms, T> warp,
        IRecall recall,
        ICondition<T> condition
    ) =>
        new None(typeof(TTerms));

    public bool Bypasses<TTerms>(IAggregateWarp<TTerms, T> warp, IScopes scopes) => false;
}
