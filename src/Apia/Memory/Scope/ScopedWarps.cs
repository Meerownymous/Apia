using System.Collections.Concurrent;
using System.Linq.Expressions;
using Apia.Memory.Entities;
using Apia.Query;
using OneOf;

namespace Apia.Memory.Scope;

/// <summary>Warps whose answers hold only what the scopes include.</summary>
public sealed class ScopedWarps(IWarps inner, IScopes scopes) : IWarps
{
    public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, IScopes precedingScopes)
    {
        var unconditionedEntities = new ConcurrentDictionary<Type, bool>();
        return inner.Results(
            query,
            recall,
            new UnconditionedEntityForbiddingScopes(
                new IntersectedScopes(precedingScopes, scopes),
                unconditionedEntities
            )
        ).Match(
            results =>
                OneOf<IAsyncEnumerable<T>, None>.FromT0(
                    WarpOrQueryAnswer(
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
                new IntersectedScopes(precedingScopes, scopes),
                unconditionedEntities
            )
        ).Match(
            result =>
                OneOf<Task<T>, None>.FromT0(
                    WarpOrQueryAnswer(result, unconditionedEntities, () => query.Result(recall))
                ),
            none => none
        );
    }

    private static async IAsyncEnumerable<T> WarpOrQueryAnswer<T>(
        IAsyncEnumerable<T> warpResults,
        IReadOnlyDictionary<Type, bool> unconditionedEntities,
        IAsyncEnumerable<T> queryResults
    )
    {
        // Once the warp's results are there, it has asked for all its scopes. So the results are read before the
        // choice.
        await foreach (var result in
            WarpOrQueryAnswer(
                await warpResults.ToListAsync(),
                unconditionedEntities,
                queryResults
            )
        )
            yield return result;
    }

    private static IAsyncEnumerable<T> WarpOrQueryAnswer<T>(
        IReadOnlyList<T> warpResults,
        IReadOnlyDictionary<Type, bool> unconditionedEntities,
        IAsyncEnumerable<T> queryResults
    ) =>
        unconditionedEntities.Count == 0
            ? warpResults.ToAsyncEnumerable()
            : queryResults;

    private static async Task<T> WarpOrQueryAnswer<T>(
        Task<T> warpResult,
        IReadOnlyDictionary<Type, bool> unconditionedEntities,
        Func<Task<T>> queryResult
    )
    {
        var result = await warpResult;
        return unconditionedEntities.Count == 0 ? result : await queryResult();
    }

    /// <summary>Two groups of scopes as one, an entity is included if every scope that covers it includes it.</summary>
    private sealed class IntersectedScopes(IScopes first, IScopes second) : IScopes
    {
        public OneOf<IScope<T>, None> Scope<T>() =>
            first.Scope<T>()
                .Match(
                    // C# does not convert an interface to a union by itself, so FromT0 does it.
                    firstScope =>
                        OneOf<IScope<T>, None>.FromT0(
                            JoinedIfCovered(firstScope, second)
                        ),
                    _ => second.Scope<T>()
                );

        private static IScope<T> JoinedIfCovered<T>(IScope<T> firstScope, IScopes second) =>
            second.Scope<T>() is { Value: IScope<T> secondScope }
                ? new JoinedScope<T>(firstScope, secondScope)
                : firstScope;

        /// <summary>Two scopes of one entity as one that allows what both allow.</summary>
        private sealed class JoinedScope<T> : ScopeEnvelope<T>
        {
            public JoinedScope(IScope<T> first, IScope<T> second)
                : this(
                    first,
                    second,
                    new Lazy<OneOf<ICondition<T>, AllIncluded, NoneIncluded, None>>(() => JoinedCondition(first, second))
                )
            {
            }

            private JoinedScope(IScope<T> first, IScope<T> second, Lazy<OneOf<ICondition<T>, AllIncluded, NoneIncluded, None>> condition)
                : base(
                    entity => first.CanRead(entity) && second.CanRead(entity),
                    entity => first.CanWrite(entity) && second.CanWrite(entity),
                    entity => first.CanDelete(entity) && second.CanDelete(entity),
                    () => condition.Value
                )
            {
            }

            private static OneOf<ICondition<T>, AllIncluded, NoneIncluded, None> JoinedCondition(
                IScope<T> first,
                IScope<T> second
            ) =>
                // A scope that includes no entity decides alone.
                first.Condition()
                    .Match(
                        condition => NarrowedByScope(condition, second),
                        _ => second.Condition(),
                        noneIncluded => noneIncluded,
                        none =>
                            second.Condition() is { Value: NoneIncluded noneIncluded }
                                ? noneIncluded
                                : OneOf<ICondition<T>, AllIncluded, NoneIncluded, None>.FromT3(none)
                    );

            private static OneOf<ICondition<T>, AllIncluded, NoneIncluded, None> NarrowedByScope(
                ICondition<T> condition,
                IScope<T> scope
            ) =>
                scope.Condition()
                    .Match(
                        // C# does not convert an interface to a union by itself, so FromT0 does it.
                        narrowing =>
                            OneOf<ICondition<T>, AllIncluded, NoneIncluded, None>.FromT0(
                                new AsCondition<T>(
                                    Conjunction(
                                        condition.Statement(),
                                        narrowing.Statement()
                                    )
                                )
                            ),
                        _ => OneOf<ICondition<T>, AllIncluded, NoneIncluded, None>.FromT0(condition),
                        noneIncluded => noneIncluded,
                        none => none
                    );

            private static Expression<Func<T, bool>> Conjunction(
                Expression<Func<T, bool>> firstStatement,
                Expression<Func<T, bool>> secondStatement
            ) =>
                Expression.Lambda<Func<T, bool>>(
                    Expression.AndAlso(
                        firstStatement.Body,
                        new ParameterReplacingVisitor(secondStatement.Parameters[0], firstStatement.Parameters[0])
                            .Visit(secondStatement.Body)
                    ),
                    firstStatement.Parameters
                );

            private sealed class ParameterReplacingVisitor(
                ParameterExpression replacedParameter,
                ParameterExpression parameter
            ) : ExpressionVisitor
            {
                protected override Expression VisitParameter(ParameterExpression node) =>
                    node == replacedParameter ? parameter : base.VisitParameter(node);
            }
        }
    }

    /// <summary>Scopes that note each scope without a condition and then include no entity of it.</summary>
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
                                _ => OneOf<IScope<T>, None>.FromT0(scope),
                                _ => OneOf<IScope<T>, None>.FromT0(scope),
                                _ => NotedForbiddingScope<T>(unconditionedEntities)
                            ),
                    none => none
                );

        private static OneOf<IScope<T>, None> NotedForbiddingScope<T>(ConcurrentDictionary<Type, bool> unconditionedEntities)
        {
            // The warp then reads nothing of this entity, and the answer of the query replaces that of the warp.
            unconditionedEntities.TryAdd(typeof(T), true);
            return new ForbiddingScope<T>();
        }
    }
}
