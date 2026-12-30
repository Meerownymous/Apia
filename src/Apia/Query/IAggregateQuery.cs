using Apia.Memory;
using Apia.Memory.Scope;
using OneOf;

namespace Apia.Query;

/// <summary>Question with many results that it finds in a recall itself.</summary>
// It has to give the same answer as long as the entities don't change.
public interface IAggregateQuery<T>
{
    /// <summary>Results, read from the recall.</summary>
    IAsyncEnumerable<T> Results(IRecall recall);

    /// <summary>Results of the warp, or <see cref="None"/> if the warp is made for other terms.</summary>
    OneOf<IAsyncEnumerable<T>, None> Results<TTerms>(IAggregateWarp<TTerms, T> warp, IRecall recall, IScopes scopes);
}
