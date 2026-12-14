using Apia.Memory;
using Apia.Memory.Scope;
using OneOf;

namespace Apia.Query;

/// <summary>
/// A projection query asked with the given terms, answering as the given function does and handing the terms to a
/// warp made for them.
/// </summary>
public sealed class TermedProjectionQuery<TTerms, T>(TTerms terms, Func<TTerms, IRecall, Task<T>> termsAsResult)
    : IProjectionQuery<T>
{
    public async Task<T> Result(IRecall recall) => await termsAsResult(terms, recall);

    public OneOf<Task<T>, None> Result<TWarpTerms>(IProjectionWarp<TWarpTerms, T> warp, IRecall recall) =>
        terms is TWarpTerms fittingTerms
            ? OneOf<Task<T>, None>.FromT0(
                warp.Result(fittingTerms, recall)
            )
            : new None(typeof(TWarpTerms));

    public bool Bypasses<TWarpTerms>(IProjectionWarp<TWarpTerms, T> warp, IScopes scopes) =>
        terms is TWarpTerms && warp.Bypasses(scopes);
}
