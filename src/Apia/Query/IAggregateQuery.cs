using Apia.Memory;
using Apia.Memory.Scope;
using OneOf;

namespace Apia.Query;

/// <summary>A deterministic question with many answers, which it finds itself in a recall.</summary>
public interface IAggregateQuery<T>
{
    /// <summary>The results of this query, read through the given recall.</summary>
    IAsyncEnumerable<T> Results(IRecall recall);

    /// <summary>The results of the given warp, or <see cref="None"/> where its terms differ.</summary>
    OneOf<IAsyncEnumerable<T>, None> Results<TTerms>(IAggregateWarp<TTerms, T> warp, IRecall recall, IScopes scopes);
}
