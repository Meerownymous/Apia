using Apia.Memory;
using Apia.Memory.Scope;
using OneOf;

namespace Apia.Query;

/// <summary>A projection query that answers as the given function does and hands no terms to a warp.</summary>
public sealed class AsProjectionQuery<T>(Func<IRecall, Task<T>> recallAsResult) : IProjectionQuery<T>
{
    public async Task<T> Result(IRecall recall) => await recallAsResult(recall);

    public OneOf<Task<T>, None> Result<TTerms>(IProjectionWarp<TTerms, T> warp, IRecall recall) =>
        new None(typeof(TTerms));

    public bool Bypasses<TTerms>(IProjectionWarp<TTerms, T> warp, IScopes scopes) => false;
}
