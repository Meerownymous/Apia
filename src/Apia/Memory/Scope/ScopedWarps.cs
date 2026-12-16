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

    /// <summary>The given scopes as one, which include an entity where every scope that covers it does.</summary>
    private sealed class JoinedScopes(IScopes first, IScopes second) : IScopes
    {
        public OneOf<IScope<T>, None> Scope<T>() =>
            first.Scope<T>()
                .Match(
                    // A scope is an interface, which becomes a union only through FromT0.
                    firstScope =>
                        OneOf<IScope<T>, None>.FromT0(
                            BothScopes(firstScope, second)
                        ),
                    _ => second.Scope<T>()
                );

        /// <summary>The given scope, joined with the second scopes where they cover its entity too.</summary>
        private static IScope<T> BothScopes<T>(IScope<T> firstScope, IScopes second) =>
            second.Scope<T>() is { Value: IScope<T> secondScope }
                ? new JoinedScope<T>(firstScope, secondScope)
                : firstScope;

        /// <summary>The given scopes of one entity as one, which include what both include and state both conditions.</summary>
        private sealed class JoinedScope<T>(IScope<T> first, IScope<T> second)
            : ScopeEnvelope<T>(
                entity => first.CanRead(entity) && second.CanRead(entity),
                entity => first.CanWrite(entity) && second.CanWrite(entity),
                entity => first.CanDelete(entity) && second.CanDelete(entity),
                () => BothConditions(first, second)
            )
        {
            /// <summary>The condition an entity meets where it meets both, or None where a scope states none.</summary>
            private static OneOf<Expression<Func<T, bool>>, None> BothConditions(IScope<T> first, IScope<T> second) =>
                first.Condition() is { Value: Expression<Func<T, bool>> firstStatement }
                && second.Condition() is { Value: Expression<Func<T, bool>> secondStatement }
                    ? BothStatements(firstStatement, secondStatement)
                    : new None(typeof(T));

            /// <summary>The statement that an entity meets where it meets both.</summary>
            private static Expression<Func<T, bool>> BothStatements(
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

// System.Linq.Expressions rewrites a tree through a class derived from its own.
#pragma warning disable APIA1003
            /// <summary>A visitor that puts the given parameter in place of the replaced one.</summary>
            private sealed class ParameterReplacingVisitor(
                ParameterExpression replacedParameter,
                ParameterExpression parameter
            ) : ExpressionVisitor
            {
                protected override Expression VisitParameter(ParameterExpression node) =>
                    node == replacedParameter ? parameter : base.VisitParameter(node);
            }
#pragma warning restore APIA1003
        }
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
    private sealed class ForbiddingScope<T>()
        : ScopeEnvelope<T>(
            _ => false,
            () => (Expression<Func<T, bool>>)(_ => false)
        );
}
