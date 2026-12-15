using System.Collections.Concurrent;
using Apia.Query;
using OneOf;

namespace Apia.Memory.Scope;

/// <summary>
/// The given warps, each handed the given scopes after the ones it is asked within; a query answers by itself where its
/// warp asks for an entity whose scope states no condition.
/// </summary>
public sealed class ScopedWarps(IWarps inner, IScopes scopes) : IWarps
{
    public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, IScopes furtherScopes)
    {
        var unstated = new ConcurrentQueue<Type>();
        return inner.Results(
            query,
            recall,
            new UnstatedScopeNotingScopes(
                new JoinedScopes(furtherScopes, scopes),
                unstated
            )
        ).Match(
            results =>
                OneOf<IAsyncEnumerable<T>, None>.FromT0(
                    Answered(
                        results,
                        unstated,
                        query.Results(recall)
                    )
                ),
            none => none
        );
    }

    public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall, IScopes furtherScopes)
    {
        var unstated = new ConcurrentQueue<Type>();
        return inner.Result(
            query,
            recall,
            new UnstatedScopeNotingScopes(
                new JoinedScopes(furtherScopes, scopes),
                unstated
            )
        ).Match(
            result =>
                OneOf<Task<T>, None>.FromT0(
                    Answered(result, unstated, () => query.Result(recall))
                ),
            none => none
        );
    }

    /// <summary>The warp's results where it asked for no entity whose scope states no condition, else the query's.</summary>
    private static async IAsyncEnumerable<T> Answered<T>(
        IAsyncEnumerable<T> warpResults,
        IReadOnlyCollection<Type> unstated,
        IAsyncEnumerable<T> queryResults
    )
    {
        // The warp has asked its scopes once its results are in, so they are read ahead of the choice.
        await foreach (var result in
            Chosen(
                await warpResults.ToListAsync(),
                unstated,
                queryResults
            )
        )
            yield return result;
    }

    /// <summary>The given results where no entity whose scope states no condition was asked for, else the query's.</summary>
    private static IAsyncEnumerable<T> Chosen<T>(
        IReadOnlyList<T> warpResults,
        IReadOnlyCollection<Type> unstated,
        IAsyncEnumerable<T> queryResults
    ) =>
        unstated.Count == 0
            ? warpResults.ToAsyncEnumerable()
            : queryResults;

    /// <summary>The warp's result where it asked for no entity whose scope states no condition, else the query's.</summary>
    private static async Task<T> Answered<T>(Task<T> warpResult, IReadOnlyCollection<Type> unstated, Func<Task<T>> queryResult)
    {
        var result = await warpResult;
        return unstated.Count == 0 ? result : await queryResult();
    }

    /// <summary>The scope of an entity from the first of the given scopes that covers it, the first asked always.</summary>
    private sealed class JoinedScopes(IScopes first, IScopes second) : IScopes
    {
        public OneOf<IScope<T>, None> Scope<T>() =>
            first.Scope<T>()
                .Match(
                    OneOf<IScope<T>, None>.FromT0,
                    _ => second.Scope<T>()
                );
    }

    /// <summary>The given scopes, noting every entity asked for whose scope states no condition.</summary>
    private sealed class UnstatedScopeNotingScopes(IScopes inner, ConcurrentQueue<Type> unstated) : IScopes
    {
        public OneOf<IScope<T>, None> Scope<T>()
        {
            var scope = inner.Scope<T>();
            scope.Switch(
                covering =>
                    covering.Condition()
                        .Switch(_ => { }, _ => unstated.Enqueue(typeof(T))),
                _ => { }
            );
            return scope;
        }
    }
}
