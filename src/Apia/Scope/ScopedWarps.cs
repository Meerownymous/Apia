using Apia.Memory;
using Apia.Memory.Entities;
using Apia.Query;
using OneOf;

namespace Apia.Scope;

/// <summary>
/// The given warps answering within the scopes, as far as the scope can test what they return, each handed the condition
/// of the scopes.
/// </summary>
public sealed class ScopedWarps(IWarps inner, IScopes scopes) : IWarps
{
    public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, ICondition<T> condition) =>
        Answers(query)
            ? inner.Results(
                query,
                recall,
                new IsInScope<T>(scopes)
            )
                .Match(
                    results =>
                        OneOf<IAsyncEnumerable<T>, None>.FromT0(
                            Included(results)
                        ),
                    none => none
                )
            : new None(query.GetType());

    public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall) =>
        Answers(query) ? inner.Result(query, recall) : new None(query.GetType());

    public OneOf<IEnumerable<Type>, None> ReadTypes<T>(IAggregateQuery<T> query) =>
        Answers(query) ? inner.ReadTypes(query) : new None(query.GetType());

    public OneOf<IEnumerable<Type>, None> ReadTypes<T>(IProjectionQuery<T> query) =>
        Answers(query) ? inner.ReadTypes(query) : new None(query.GetType());

    /// <summary>
    /// Whether every scoped type the aggregate's warp names is the type of its results, which the scope tests one by
    /// one, and the scope of that type states its condition, so a warp that limits its read narrows first.
    /// </summary>
    private bool Answers<T>(IAggregateQuery<T> query) =>
        inner.ReadTypes(query)
            .Match(
                named => !named.Any(type => type != typeof(T) && scopes.Covers(type)),
                _ => true
            )
                && scopes.Scope<T>()
                    .Match(
                        scope =>
                            scope.Condition()
                                .Match(_ => true, _ => false),
                        _ => true
                    );

    /// <summary>Whether the projection's warp names only unscoped types, since the scope tests entities and a projection computes a value.</summary>
    private bool Answers<T>(IProjectionQuery<T> query) =>
        inner.ReadTypes(query)
            .Match(named => !named.Any(scopes.Covers), _ => true);

    /// <summary>The results the scope of their type includes, all of them where no scope covers it.</summary>
    private IAsyncEnumerable<T> Included<T>(IAsyncEnumerable<T> results) =>
        scopes.Scope<T>()
            .Match(
                scope => results.Where(result => scope.Includes(result)),
                _ => results
            );
}
