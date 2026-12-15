using System.Collections.Concurrent;
using System.Linq.Expressions;
using Apia.Query;
using OneOf;

namespace Apia.Memory.Scope;

/// <summary>Warps that answer within the given scopes; where a scope states no condition, the query answers.</summary>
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

    /// <summary>The warp's results, or the query's where a scope states no condition.</summary>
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

    /// <summary>The given results, or the query's where a scope states no condition.</summary>
    private static IAsyncEnumerable<T> Answered<T>(
        IReadOnlyList<T> warpResults,
        IReadOnlyDictionary<Type, bool> unconditionedEntities,
        IAsyncEnumerable<T> queryResults
    ) =>
        unconditionedEntities.Count == 0
            ? warpResults.ToAsyncEnumerable()
            : queryResults;

    /// <summary>The warp's result, or the query's where a scope states no condition.</summary>
    private static async Task<T> Answered<T>(
        Task<T> warpResult,
        IReadOnlyDictionary<Type, bool> unconditionedEntities,
        Func<Task<T>> queryResult
    )
    {
        var result = await warpResult;
        return unconditionedEntities.Count == 0 ? result : await queryResult();
    }

    /// <summary>The given scopes as one; the first that covers an entity answers for it.</summary>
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
    /// The given scopes; a scope without a condition is noted and answers as one that includes no entity.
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
