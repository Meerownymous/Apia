using Apia.Memory;
using Apia.Memory.Scope;
using OneOf;

namespace Apia.Query;

/// <summary>A deterministic question with exactly one answer, which it finds itself in a recall.</summary>
public interface IProjectionQuery<T>
{
    /// <summary>The result of this query, read through the given recall.</summary>
    Task<T> Result(IRecall recall);

    /// <summary>The result of the given warp, or <see cref="None"/> where its terms differ.</summary>
    OneOf<Task<T>, None> Result<TTerms>(IProjectionWarp<TTerms, T> warp, IRecall recall, IScopes scopes);
}
