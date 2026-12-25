using Apia.Memory;
using Apia.Memory.Scope;
using OneOf;

namespace Apia.Query;

/// <summary>A question with many results, which it finds itself in a recall.</summary>
// As long as the entities stay the same, it has to give the same answer.
public interface IAggregateQuery<T>
{
    /// <summary>The results of this query, read from the given recall.</summary>
    IAsyncEnumerable<T> Results(IRecall recall);

    /// <summary>The results of the given warp, or <see cref="None"/> if the warp is made for other terms.</summary>
    OneOf<IAsyncEnumerable<T>, None> Results<TTerms>(IAggregateWarp<TTerms, T> warp, IRecall recall, IScopes scopes);
}
