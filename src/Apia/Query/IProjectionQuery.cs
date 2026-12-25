using Apia.Memory;
using Apia.Memory.Scope;
using OneOf;

namespace Apia.Query;

/// <summary>A question with exactly one result, which it finds itself in a recall.</summary>
// As long as the entities stay the same, it has to give the same answer.
public interface IProjectionQuery<T>
{
    /// <summary>The result of this query, read from the given recall.</summary>
    Task<T> Result(IRecall recall);

    /// <summary>The result of the given warp, or <see cref="None"/> if the warp is made for other terms.</summary>
    OneOf<Task<T>, None> Result<TTerms>(IProjectionWarp<TTerms, T> warp, IRecall recall, IScopes scopes);
}
