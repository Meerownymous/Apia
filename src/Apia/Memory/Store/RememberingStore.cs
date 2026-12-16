using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using OneOf;

namespace Apia.Memory.Store;

/// <summary>A store that answers a read by id and a read of all entities again, while the commit count of its entity stands.</summary>
public sealed class RememberingStore<T> : StoreEnvelope<T>
{
    /// <summary>The count the answers stand under before the first read, behind every count of commits.</summary>
    private const long COUNT_BEFORE_FIRST_READ = -1;

    /// <summary>The given store, remembering its answers under the counts.</summary>
    public RememberingStore(IStore<T> inner, ICommitCounts counts)
        : this(
            inner,
            counts,
            new StrongBox<RememberedAnswers>(
                NoAnswers(COUNT_BEFORE_FIRST_READ)
            )
        )
    {
    }

    private RememberingStore(IStore<T> inner, ICommitCounts counts, StrongBox<RememberedAnswers> rememberedAnswers)
        : base(
            async id =>
            {
                // The count is read ahead of the store, so an answer is never older than the count it is remembered under.
                var answers = Renewed(
                    rememberedAnswers,
                    await counts.Count<T>()
                );
                if (!answers.ById.TryGetValue(id, out var answer))
                {
                    answer = await inner.Entity(id);
                    answers.ById[id] = answer;
                }
                return answer;
            },
            inner.Versions,
            () => All(inner, counts, rememberedAnswers),
            inner.Matching,
            inner.Write
        )
    {
    }

    /// <summary>All entities, as remembered under their count or read from the store and remembered.</summary>
    private static async IAsyncEnumerable<T> All(IStore<T> inner, ICommitCounts counts, StrongBox<RememberedAnswers> rememberedAnswers)
    {
        var answers = Renewed(
            rememberedAnswers,
            await counts.Count<T>()
        );
        await foreach (var entity in
            answers.All.Match(
                entities => entities.ToAsyncEnumerable(),
                _ => Remembered(inner.All(), rememberedAnswers, answers)
            )
        )
            yield return entity;
    }

    /// <summary>The entities, remembered as all of them once read to their end.</summary>
    private static async IAsyncEnumerable<T> Remembered(
        IAsyncEnumerable<T> entities, StrongBox<RememberedAnswers> rememberedAnswers, RememberedAnswers answers
    )
    {
        var readEntities = new List<T>();
        await foreach (var entity in entities)
        {
            readEntities.Add(entity);
            yield return entity;
        }
        lock (rememberedAnswers)
        {
            // A count that moved meanwhile has renewed the answers, and the entities belong to the old count.
            if (ReferenceEquals(rememberedAnswers.Value, answers))
                rememberedAnswers.Value = answers with { All = readEntities };
        }
    }

    /// <summary>
    /// The answers remembered under the count, renewed where the count moved past them, and fresh ones for a count behind.
    /// </summary>
    private static RememberedAnswers Renewed(StrongBox<RememberedAnswers> rememberedAnswers, long count)
    {
        RememberedAnswers answers;
        lock (rememberedAnswers)
        {
            if (count > rememberedAnswers.Value.Count)
                rememberedAnswers.Value = NoAnswers(count);
            answers = count == rememberedAnswers.Value.Count ? rememberedAnswers.Value : NoAnswers(count);
        }
        return answers;
    }

    /// <summary>No answers yet, under the count.</summary>
    private static RememberedAnswers NoAnswers(long count) => new(count, new(), new None());

    /// <summary>The answers of the store under one commit count: by id, and all entities where they were read.</summary>
    private sealed record RememberedAnswers(
        long Count,
        ConcurrentDictionary<Guid, OneOf<Versioned<T>, NotFound>> ById,
        OneOf<IReadOnlyCollection<T>, None> All
    );
}
