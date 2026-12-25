using System.Collections.Concurrent;
using System.Linq.Expressions;
using Apia.Memory.Entities;
using Apia.Query;
using OneOf;

namespace Apia.Memory.Scope;

/// <summary>The given warps, whose answers hold only what the scopes include.</summary>
// If a scope has no condition, the query answers in place of its warp.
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
                new IntersectedScopes(precedingScopes, scopes),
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

    /// <summary>The results of the warp, or those of the query if a scope has no condition.</summary>
    private static async IAsyncEnumerable<T> Answered<T>(
        IAsyncEnumerable<T> warpResults,
        IReadOnlyDictionary<Type, bool> unconditionedEntities,
        IAsyncEnumerable<T> queryResults
    )
    {
        // Once the warp's results are there, it has asked for all its scopes. So the results are read before the
        // choice.
        await foreach (var result in
            Answered(
                await warpResults.ToListAsync(),
                unconditionedEntities,
                queryResults
            )
        )
            yield return result;
    }

    /// <summary>The results of the warp, or those of the query if a scope has no condition.</summary>
    private static IAsyncEnumerable<T> Answered<T>(
        IReadOnlyList<T> warpResults,
        IReadOnlyDictionary<Type, bool> unconditionedEntities,
        IAsyncEnumerable<T> queryResults
    ) =>
        unconditionedEntities.Count == 0
            ? warpResults.ToAsyncEnumerable()
            : queryResults;

    /// <summary>The result of the warp, or that of the query if a scope has no condition.</summary>
    private static async Task<T> Answered<T>(
        Task<T> warpResult,
        IReadOnlyDictionary<Type, bool> unconditionedEntities,
        Func<Task<T>> queryResult
    )
    {
        var result = await warpResult;
        return unconditionedEntities.Count == 0 ? result : await queryResult();
    }

    /// <summary>The given scopes as one, which include an entity if every scope that covers it does.</summary>
    private sealed class IntersectedScopes(IScopes first, IScopes second) : IScopes
    {
        public OneOf<IScope<T>, None> Scope<T>() =>
            first.Scope<T>()
                .Match(
                    // C# does not convert an interface to a union by itself, so FromT0 does it.
                    firstScope =>
                        OneOf<IScope<T>, None>.FromT0(
                            Joined(firstScope, second)
                        ),
                    _ => second.Scope<T>()
                );

        /// <summary>The first scope, joined with the second one if that covers the same entity.</summary>
        private static IScope<T> Joined<T>(IScope<T> firstScope, IScopes second) =>
            second.Scope<T>() is { Value: IScope<T> secondScope }
                ? new JoinedScope<T>(firstScope, secondScope)
                : firstScope;

        /// <summary>Two scopes of one entity as one, which allows what both allow and has both conditions.</summary>
        private sealed class JoinedScope<T> : ScopeEnvelope<T>
        {
            /// <summary>The given scopes as one, whose condition is built once.</summary>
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

            /// <summary>The condition of both scopes together, or None if one of them has no condition.</summary>
            // A scope that includes no entity decides alone.
            private static OneOf<ICondition<T>, AllIncluded, NoneIncluded, None> JoinedCondition(
                IScope<T> first,
                IScope<T> second
            ) =>
                first.Condition()
                    .Match(
                        condition => Narrowed(condition, second),
                        _ => second.Condition(),
                        noneIncluded => noneIncluded,
                        none =>
                            second.Condition() is { Value: NoneIncluded noneIncluded }
                                ? noneIncluded
                                : OneOf<ICondition<T>, AllIncluded, NoneIncluded, None>.FromT3(none)
                    );

            /// <summary>The condition, joined with that of the scope.</summary>
            private static OneOf<ICondition<T>, AllIncluded, NoneIncluded, None> Narrowed(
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

            /// <summary>Both statements as one, which holds for an entity if both hold.</summary>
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

            /// <summary>A visitor that replaces one parameter with another.</summary>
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

    /// <summary>The given scopes, where a scope without a condition is noted and then includes no entity.</summary>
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
                                _ => Forbidding<T>(unconditionedEntities)
                            ),
                    none => none
                );

        /// <summary>A scope that includes no entity, once its entity is noted.</summary>
        private static OneOf<IScope<T>, None> Forbidding<T>(ConcurrentDictionary<Type, bool> unconditionedEntities)
        {
            // The warp then reads nothing of this entity, and the answer of the query replaces that of the warp.
            unconditionedEntities.TryAdd(typeof(T), true);
            return new ForbiddingScope<T>();
        }
    }
}
