using Apia.Memory;
using Apia.Memory.Scope;
using OneOf;

namespace Apia.Query;

/// <summary>Question with exactly one result that it finds in a recall itself.</summary>
// It has to give the same answer as long as the entities don't change.
public interface IProjectionQuery<T>
{
    /// <summary>Result, read from the recall.</summary>
    Task<T> Result(IRecall recall);

    /// <summary>Result of the warp, or <see cref="None"/> if the warp is made for other terms.</summary>
    OneOf<Task<T>, None> Result<TTerms>(IProjectionWarp<TTerms, T> warp, IRecall recall, IScopes scopes);
}
