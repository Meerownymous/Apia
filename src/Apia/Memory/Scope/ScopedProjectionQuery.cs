using Apia.Memory;
using Apia.Query;
using OneOf;

namespace Apia.Memory.Scope;

/// <summary>Projection query that sees only what the scopes include, even through its warp.</summary>
public sealed class ScopedProjectionQuery<T>(IProjectionQuery<T> query, IScopes scopes) : IProjectionQuery<T>
{
    public Task<T> Result(IRecall recall) =>
        query.Result(new ScopedRecall(recall, scopes));

    public OneOf<Task<T>, None> Result<TTerms>(
        IProjectionWarp<TTerms, T> warp,
        IRecall recall,
        IScopes precedingScopes
    ) =>
        new ScopedWarps(
            warp.AsWarps(),
            scopes
        ).Result(
            query,
            new ScopedRecall(recall, scopes),
            precedingScopes
        );

    public override string ToString() => $"{query}";
}
