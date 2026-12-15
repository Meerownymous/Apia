using System.Collections.Concurrent;
using System.Linq.Expressions;
using Apia.Query;
using OneOf;

namespace Apia.Memory.Scope;

/// <summary>
/// The given warps, each handed the given scopes behind the ones it is asked within, answering with its query's own
/// answer where the warp asks for an entity whose scope keeps its rule outside the condition language.
/// </summary>
public sealed class ScopedWarps(IWarps inner, IScopes scopes) : IWarps
{
    public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, IScopes precedingScopes)
    {
        var unconditionedEntities = new ConcurrentDictionary<Type, bool>();
        return inner.Results(
            query,
            recall,
            new UnconditionedEntityForbiddingScopes(
                new JoinedScopes(precedingScopes, scopes),
                unconditionedEntities
            )
        ).Match(
            results =>
                OneOf<IAsyncEnumerable<T>, None>.FromT0(
                    Answered(
                        results,
                        unconditionedEntities,
                        query.Results(recall)
                    )
                ),
            none => none
        );
    }

    public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall, IScopes precedingScopes)
    {
        var unconditionedEntities = new ConcurrentDictionary<Type, bool>();
        return inner.Result(
            query,
            recall,
            new UnconditionedEntityForbiddingScopes(
                new JoinedScopes(precedingScopes, scopes),
                unconditionedEntities
            )
        ).Match(
            result =>
                OneOf<Task<T>, None>.FromT0(
                    Answered(result, unconditionedEntities, () => query.Result(recall))
                ),
            none => none
        );
    }

    /// <summary>
    /// The warp's results where every entity it asked for has a scope that states its condition, else the query's.
    /// </summary>
    private static async IAsyncEnumerable<T> Answered<T>(
        IAsyncEnumerable<T> warpResults,
        IReadOnlyDictionary<Type, bool> unconditionedEntities,
        IAsyncEnumerable<T> queryResults
    )
    {
        // The warp has asked its scopes once its results are in, so they are read ahead of the choice.
        await foreach (var result in
            Answered(
                await warpResults.ToListAsync(),
                unconditionedEntities,
                queryResults
            )
        )
            yield return result;
    }

    /// <summary>
    /// The given results where every entity the warp asked for has a scope that states its condition, else the query's.
    /// </summary>
    private static IAsyncEnumerable<T> Answered<T>(
        IReadOnlyList<T> warpResults,
        IReadOnlyDictionary<Type, bool> unconditionedEntities,
        IAsyncEnumerable<T> queryResults
    ) =>
        unconditionedEntities.Count == 0
            ? warpResults.ToAsyncEnumerable()
            : queryResults;

    /// <summary>
    /// The warp's result where every entity it asked for has a scope that states its condition, else the query's.
    /// </summary>
    private static async Task<T> Answered<T>(
        Task<T> warpResult,
        IReadOnlyDictionary<Type, bool> unconditionedEntities,
        Func<Task<T>> queryResult
    )
    {
        var result = await warpResult;
        return unconditionedEntities.Count == 0 ? result : await queryResult();
    }

    /// <summary>
    /// Scopes answering for each entity with the scope of the first of the given scopes that covers it, the first
    /// asked always.
    /// </summary>
    private sealed class JoinedScopes(IScopes first, IScopes second) : IScopes
    {
        public OneOf<IScope<T>, None> Scope<T>() =>
            first.Scope<T>()
                .Match(
                    OneOf<IScope<T>, None>.FromT0,
                    _ => second.Scope<T>()
                );
    }

    /// <summary>
    /// The given scopes, answering a scope that includes no entity for each entity whose scope keeps its rule outside
    /// the condition language, and noting that entity into the given ones.
    /// </summary>
    private sealed class UnconditionedEntityForbiddingScopes(
        IScopes inner,
        ConcurrentDictionary<Type, bool> unconditionedEntities
    ) : IScopes
    {
        public OneOf<IScope<T>, None> Scope<T>() =>
            inner.Scope<T>()
                .Match(
                    scope =>
                        scope.Condition()
                            .Match(
                                _ => OneOf<IScope<T>, None>.FromT0(scope),
                                _ => Forbidding<T>(unconditionedEntities)
                            ),
                    none => none
                );

        /// <summary>A scope that includes no entity, the entity noted into the given ones.</summary>
        private static OneOf<IScope<T>, None> Forbidding<T>(ConcurrentDictionary<Type, bool> unconditionedEntities)
        {
            // Its warp reads nothing of the entity then, and its answer gives way to the query's.
            unconditionedEntities.TryAdd(typeof(T), true);
            return new ForbiddingScope<T>();
        }
    }

    /// <summary>A scope that no entity is in.</summary>
    private sealed class ForbiddingScope<T> : IScope<T>
    {
        public bool Includes(T entity) => false;

        public bool CanWrite(T entity) => false;

        public bool CanDelete(T entity) => false;

        public OneOf<Expression<Func<T, bool>>, None> Condition() => (Expression<Func<T, bool>>)(_ => false);
    }
}
