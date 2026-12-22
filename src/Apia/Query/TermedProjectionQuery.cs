using Apia.Memory;
using Apia.Memory.Scope;
using OneOf;

namespace Apia.Query;

/// <summary>A projection query with terms, which answers by itself or through a warp made for the same terms.</summary>
public sealed class TermedProjectionQuery<TTerms, T>(TTerms terms, Func<TTerms, IRecall, Task<T>> result)
    : IProjectionQuery<T>
{
    public async Task<T> Result(IRecall recall) => await result(terms, recall);

    public OneOf<Task<T>, None> Result<TWarpTerms>(IProjectionWarp<TWarpTerms, T> warp, IRecall recall, IScopes scopes) =>
        // A query meets every warp, and their terms and results alone tell which fits.
#pragma warning disable STRICT1022
        terms is TWarpTerms fittingTerms
            ? OneOf<Task<T>, None>.FromT0(
                warp.Result(fittingTerms, recall, scopes)
            )
            : new None(typeof(TWarpTerms));
#pragma warning restore STRICT1022
}
