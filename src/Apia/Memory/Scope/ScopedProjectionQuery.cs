using Apia.Memory;
using Apia.Query;
using OneOf;

namespace Apia.Memory.Scope;

/// <summary>The given query, which sees only what the scopes include, through its warp too.</summary>
public sealed class ScopedProjectionQuery<T>(IProjectionQuery<T> query, IScopes scopes) : IProjectionQuery<T>
{
    public Task<T> Result(IRecall recall) =>
        query.Result(
            new ScopedRecall(recall, scopes)
        );

    public OneOf<Task<T>, None> Result<TTerms>(
        IProjectionWarp<TTerms, T> warp,
        IRecall recall,
        IScopes precedingScopes
    ) =>
        new ScopedWarps(
            new EmptyWarps()
                .With(warp),
            scopes
        ).Result(
            query,
            new ScopedRecall(recall, scopes),
            precedingScopes
        );

    public override string ToString() => $"{query}";
}
