using Apia.Memory;
using Apia.Memory.Scope;
using OneOf;

namespace Apia.Query;

/// <summary>Projection query with terms, answered by the query itself or by a warp for the same terms.</summary>
public sealed class TermedProjectionQuery<TTerms, T>(TTerms terms, Func<TTerms, IRecall, Task<T>> result)
    : IProjectionQuery<T>
{
    public async Task<T> Result(IRecall recall) => await result(terms, recall);

    public OneOf<Task<T>, None> Result<TWarpTerms>(IProjectionWarp<TWarpTerms, T> warp, IRecall recall, IScopes scopes) =>
#pragma warning disable SNIP1022_ClassQuestion
        terms is TWarpTerms fittingTerms
            ? OneOf<Task<T>, None>.FromT0(
                warp.Result(fittingTerms, recall, scopes)
            )
            : new None(typeof(TWarpTerms));
#pragma warning restore SNIP1022_ClassQuestion
}
