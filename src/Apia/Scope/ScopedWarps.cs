using Apia.Memory;
using Apia.Memory.Vault;
using Apia.Query;
using OneOf;

namespace Apia.Scope;

/// <summary>
/// The given warps as they answer within the scopes for one filter value: an aggregate's results pass the scope of the
/// type they are, and a warp naming a scoped type whose answer cannot be filtered leaves the query to answer itself.
/// </summary>
public sealed class ScopedWarps<TFilter>(IWarps inner, IScopes<TFilter> scopes, TFilter filter) : IWarps
{
    public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, IConditions conditions)
        => Answers(query)
            ? inner.Results(query, recall, conditions).Match<OneOf<IAsyncEnumerable<T>, None>>(
                results => OneOf<IAsyncEnumerable<T>, None>.FromT0(Included(results)),
                none => none)
            : new None();

    public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall, IConditions conditions)
        => Answers(query) ? inner.Result(query, recall, conditions) : new None();

    public OneOf<IEnumerable<Type>, None> ReadTypes<T>(IAggregateQuery<T> query)
        => Answers(query) ? inner.ReadTypes(query) : new None();

    public OneOf<IEnumerable<Type>, None> ReadTypes<T>(IProjectionQuery<T> query)
        => Answers(query) ? inner.ReadTypes(query) : new None();

    /// <summary>Whether the aggregate's warp names no scoped type besides the one its results are, which the scope filters.</summary>
    private bool Answers<T>(IAggregateQuery<T> query)
        => inner.ReadTypes(query).Match(
            named => !named.Any(type => type != typeof(T) && scopes.Covers(type)),
            _ => true);

    /// <summary>Whether the projection's warp names no scoped type, since a computed result cannot be filtered.</summary>
    private bool Answers<T>(IProjectionQuery<T> query)
        => inner.ReadTypes(query).Match(named => !named.Any(scopes.Covers), _ => true);

    /// <summary>The results the scope of their type includes, all of them where no scope covers it.</summary>
    private IAsyncEnumerable<T> Included<T>(IAsyncEnumerable<T> results)
        => scopes.Scope<T>().Match(
            scope => results.Where(result => scope.Includes(result, filter)),
            _ => results);
}
