using System.Collections.Concurrent;
using System.Text.Json;
using Apia.Memory;
using Apia.Memory.Entities;
using Apia.Memory.Scope;
using OneOf;

namespace Apia.Query;

/// <summary>
/// The given warps, failing where a warp's answer differs from its query's own, or where the query opens an entity
/// that the warp neither reads through its recall nor asks its scopes for.
/// </summary>
public sealed class AnswerVerifyingWarps(IWarps inner) : IWarps
{
    public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, IScopes scopes)
    {
        var readEntities = new ConcurrentDictionary<Type, bool>();
        return inner.Results(
            query,
            new EntityNotingRecall(recall, readEntities),
            new EntityNotingScopes(scopes, readEntities)
        ).Match(
            warpResults =>
                OneOf<IAsyncEnumerable<T>, None>.FromT0(
                    Verified(query, warpResults, recall, readEntities)
                ),
            none => none
        );
    }

    public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall, IScopes scopes)
    {
        var readEntities = new ConcurrentDictionary<Type, bool>();
        return inner.Result(
            query,
            new EntityNotingRecall(recall, readEntities),
            new EntityNotingScopes(scopes, readEntities)
        ).Match(
            warpResult =>
                OneOf<Task<T>, None>.FromT0(
                    Verified(query, warpResult, recall, readEntities)
                ),
            none => none
        );
    }

    /// <summary>The warp's results, streamed once the query's own implementation has answered the same.</summary>
    private static async IAsyncEnumerable<T> Verified<T>(
        IAggregateQuery<T> query,
        IAsyncEnumerable<T> warpResults,
        IRecall recall,
        IReadOnlyDictionary<Type, bool> readEntities
    )
    {
        var answer = await warpResults.ToListAsync();
        var openedEntities = new ConcurrentDictionary<Type, bool>();
        Verify(
            query.GetType(),
            AsSortedJson(answer),
            AsSortedJson(
                await query.Results(
                    new EntityNotingRecall(recall, openedEntities)
                ).ToListAsync()
            ),
            Unread(openedEntities, readEntities)
        );
        foreach (var result in answer)
            yield return result;
    }

    /// <summary>The warp's result, once the query's own implementation has answered the same.</summary>
    private static async Task<T> Verified<T>(
        IProjectionQuery<T> query,
        Task<T> warpResult,
        IRecall recall,
        IReadOnlyDictionary<Type, bool> readEntities
    )
    {
        var answer = await warpResult;
        var openedEntities = new ConcurrentDictionary<Type, bool>();
        Verify(
            query.GetType(),
            AsJson(answer),
            AsJson(
                await query.Result(
                    new EntityNotingRecall(recall, openedEntities)
                )
            ),
            Unread(openedEntities, readEntities)
        );
        return answer;
    }

    /// <summary>Throws where the two answers differ or the warp reads an entity without asking its scopes for it.</summary>
    private static void Verify(Type query, string warpAnswer, string queryAnswer, IEnumerable<Type> unaskedEntities)
    {
        if (warpAnswer != queryAnswer)
            throw new InvalidOperationException(
                $"The warp of {query.Name} answers {warpAnswer} where {query.Name} itself answers {queryAnswer}."
            );
        var names = unaskedEntities.Select(entity => $"{entity}")
            .Order(StringComparer.Ordinal)
            .ToList();
        if (names.Count > 0)
            throw new InvalidOperationException(
                $"The warp of {query.Name} asks no scope of {string.Join(", ", names)}, which {query.Name} reads. Have "
                + "it narrow every entity it reads past its recall by new IsInScope<T>(scopes)."
            );
    }

    /// <summary>The entities the query opened and the warp neither recalled nor asked its scopes for.</summary>
    private static IEnumerable<Type> Unread(
        IReadOnlyDictionary<Type, bool> openedEntities,
        IReadOnlyDictionary<Type, bool> readEntities
    ) =>
        openedEntities.Keys.Where(entity => !readEntities.ContainsKey(entity));

    /// <summary>The given value as JSON.</summary>
    private static string AsJson<T>(T value) => JsonSerializer.Serialize(value);

    /// <summary>The given results as a JSON array, ordered by each result's own JSON so that order makes no difference.</summary>
    private static string AsSortedJson<T>(IEnumerable<T> results) =>
        $"[{string.Join(",", results.Select(result => JsonSerializer.Serialize(result)).Order(StringComparer.Ordinal))}]";

    /// <summary>The given recall, noting every entity opened through it; a query asked within answers by itself.</summary>
    private sealed class EntityNotingRecall(IRecall inner, ConcurrentDictionary<Type, bool> openedEntities) : IRecall
    {
        public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) => query.Results(this);

        public Task<T> Projection<T>(IProjectionQuery<T> query) => query.Result(this);

        public IEntities<T> Entities<T>()
        {
            openedEntities.TryAdd(typeof(T), true);
            return inner.Entities<T>();
        }
    }

    /// <summary>The given scopes, noting every entity asked for.</summary>
    private sealed class EntityNotingScopes(IScopes inner, ConcurrentDictionary<Type, bool> askedEntities) : IScopes
    {
        public OneOf<IScope<T>, None> Scope<T>()
        {
            askedEntities.TryAdd(typeof(T), true);
            return inner.Scope<T>();
        }
    }
}
