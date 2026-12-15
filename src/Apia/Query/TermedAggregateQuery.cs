using Apia.Memory;
using Apia.Memory.Scope;
using OneOf;

namespace Apia.Query;

/// <summary>
/// An aggregate query asked with the given terms, answering as the given function does and handing the terms to a warp
/// made for them.
/// </summary>
public sealed class TermedAggregateQuery<TTerms, T>(
    TTerms terms,
    Func<TTerms, IRecall, IAsyncEnumerable<T>> termsAsResults
) : IAggregateQuery<T>
{
    public IAsyncEnumerable<T> Results(IRecall recall) => termsAsResults(terms, recall);

    public OneOf<IAsyncEnumerable<T>, None> Results<TWarpTerms>(
        IAggregateWarp<TWarpTerms, T> warp,
        IRecall recall,
        IScopes scopes
    ) =>
        terms is TWarpTerms fittingTerms
            ? OneOf<IAsyncEnumerable<T>, None>.FromT0(
                warp.Results(fittingTerms, recall, scopes)
            )
            : new None(typeof(TWarpTerms));
}
