using System.Runtime.CompilerServices;
using Apia.Memory.Branch.Counts;
using OneOf;

namespace Apia.Memory.Store;

/// <summary>A store that answers a read of all entities again, while the commit count of its entity stands.</summary>
public sealed class RememberingStore<T> : StoreEnvelope<T>
{
    /// <summary>A count below every count of commits.</summary>
    private const long NO_COUNT = -1;

    /// <summary>The given store, remembering all entities under the commit count the reads give beside them.</summary>
    public RememberingStore(IStore<T> inner, ICountedReads reads)
        : this(
            inner,
            reads,
            new StrongBox<RememberedAnswers>(
                EmptyAnswers(NO_COUNT)
            )
        )
    {
    }

    private RememberingStore(IStore<T> inner, ICountedReads reads, StrongBox<RememberedAnswers> rememberedAnswers)
        : base(
            inner.Entity,
            inner.Versions,
            () =>
                reads.Entities<T>((count, stores) =>
                    All(
                        Renewed(rememberedAnswers, count),
                        stores.Store<T>(),
                        rememberedAnswers
                    )
                ),
            inner.Matching,
            inner.Write
        )
    {
    }

    /// <summary>All entities, as remembered among the answers or read from the store and remembered.</summary>
    private static IAsyncEnumerable<T> All(
        RememberedAnswers answers, IStore<T> store, StrongBox<RememberedAnswers> rememberedAnswers
    ) =>
        answers.All.Match(
            entities => entities.ToAsyncEnumerable(),
            _ => Remembered(store.All(), rememberedAnswers, answers)
        );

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
            if (count > rememberedAnswers.Value!.Count)
                rememberedAnswers.Value = EmptyAnswers(count);
            answers = count == rememberedAnswers.Value.Count ? rememberedAnswers.Value : EmptyAnswers(count);
        }
        return answers;
    }

    /// <summary>Answers under the count, holding none.</summary>
    private static RememberedAnswers EmptyAnswers(long count) => new(count, new None());

    /// <summary>The answers of the store under one commit count: all entities, where they were read.</summary>
    private sealed record RememberedAnswers(long Count, OneOf<IReadOnlyCollection<T>, None> All);
}
