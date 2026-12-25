using Apia.Memory;
using Apia.Memory.Scope;
using OneOf;

namespace Apia.Query;

/// <summary>An aggregate query with terms, which answers by itself or through a warp made for the same terms.</summary>
public sealed class TermedAggregateQuery<TTerms, T>(
    TTerms terms,
    Func<TTerms, IRecall, IAsyncEnumerable<T>> results
) : IAggregateQuery<T>
{
    public IAsyncEnumerable<T> Results(IRecall recall) => results(terms, recall);

    public OneOf<IAsyncEnumerable<T>, None> Results<TWarpTerms>(
        IAggregateWarp<TWarpTerms, T> warp,
        IRecall recall,
        IScopes scopes
    ) =>
        // A query is offered every warp, and only the types of the terms and results tell which one fits.
#pragma warning disable STRICT1022
        terms is TWarpTerms fittingTerms
            ? OneOf<IAsyncEnumerable<T>, None>.FromT0(
                warp.Results(fittingTerms, recall, scopes)
            )
            : new None(typeof(TWarpTerms));
#pragma warning restore STRICT1022
}
