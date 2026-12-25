using System.Runtime.CompilerServices;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Questions;
using Apia.Memory.Entities;
using Apia.Memory.Store;
using Apia.Query;
using OneOf;

namespace Apia.Memory;

/// <summary>
/// The given memory, which asks each query twice and throws InvalidOperationException if the two answers differ.
/// </summary>
/// <remarks>A query that throws when it is asked again throws InvalidOperationException too.</remarks>
// If something was written in between, a difference is ignored.
public sealed class DeterminismVerifyingMemory : MemoryEnvelope
{
    /// <summary>The given memory, which asks each query twice.</summary>
    public DeterminismVerifyingMemory(IMemory inner)
        : this(
            inner,
            new StrongBox<long>(),
            new StrongBox<long>()
        )
    {
    }

    private DeterminismVerifyingMemory(IMemory inner, StrongBox<long> startedWrites, StrongBox<long> finishedWrites)
        : base(
            () => new DeterminismVerifyingRecall(startedWrites, finishedWrites, inner.Recall()),
            () => new DeterminismVerifyingMemorizing(startedWrites, finishedWrites, inner.Memorizing()),
            scopes =>
                new DeterminismVerifyingMemory(
                    inner.Scoped(scopes),
                    startedWrites,
                    finishedWrites
                )
        )
    {
    }

    /// <summary>The given recall, which asks each query twice.</summary>
    private sealed class DeterminismVerifyingRecall(StrongBox<long> startedWrites, StrongBox<long> finishedWrites, IRecall inner)
        : IRecall
    {
        public async IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query)
        {
            foreach (var result in
                await VerifiedAnswer(
                    QuietSinceNow(startedWrites, finishedWrites),
                    () =>
                        inner.Aggregate(query)
                            .ToListAsync()
                            .AsTask(),
                    inner,
                    query
                )
            )
                yield return result;
        }

        public Task<T> Projection<T>(IProjectionQuery<T> query) =>
            Single(
                VerifiedAnswer(
                    QuietSinceNow(startedWrites, finishedWrites),
                    () =>
                        Listed(
                            inner.Projection(query)
                        ),
                    inner,
                    query
                )
            );

        public IEntities<T> Entities<T>() => inner.Entities<T>();

        /// <summary>The only result of the answer.</summary>
        private static async Task<T> Single<T>(Task<List<T>> answer) => (await answer)[0];

        /// <summary>The result as a list of one.</summary>
        private static async Task<List<T>> Listed<T>(Task<T> result) => [await result];

        /// <summary>Whether no write has run between this call and the call of the function.</summary>
        // The finished writes are read first, so equal counts mean that no write was running at that moment.
        private static Func<bool> QuietSinceNow(StrongBox<long> startedWrites, StrongBox<long> finishedWrites)
        {
            var finishedBefore = Interlocked.Read(ref finishedWrites.Value);
            var startedBefore = Interlocked.Read(ref startedWrites.Value);
            return () =>
                finishedBefore == startedBefore
                    && Interlocked.Read(ref startedWrites.Value) == startedBefore;
        }

        /// <summary>The first of two answers; throws if they differ although nothing was written in between.</summary>
        private static async Task<List<T>> VerifiedAnswer<T>(Func<bool> quiet, Func<Task<List<T>>> ask, IRecall recall, object query)
        {
            var (first, second) = await TwoAnswers(quiet, ask, query);
            if (!await AnswersAgree(first, second, recall) && quiet())
                throw new InvalidOperationException(
                    DifferingAnswersMessage(query)
                );
            return first;
        }

        /// <summary>
        /// The answers of two asks; if the second throws beside a write, the first answer stands for both.
        /// </summary>
        private static async Task<(List<T> First, List<T> Second)> TwoAnswers<T>(Func<bool> quiet, Func<Task<List<T>>> ask, object query)
        {
            var first = await ask();
            var second = first;
            try
            {
                second = await ask();
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception failure)
            {
                if (quiet())
                    throw new InvalidOperationException(
                        SecondAskThrowingMessage(query),
                        failure
                    );
            }
            return (first, second);
        }

        /// <summary>Whether both answers are equal, or cannot be compared for sure.</summary>
        private static Task<bool> AnswersAgree<T>(List<T> first, List<T> second, IRecall recall) =>
            new AreAnswersEqualQuery<T>(first, second, () => true)
                .Result(recall);

        /// <summary>The message for a query whose two answers differ.</summary>
        private static string DifferingAnswersMessage(object query) =>
            $"The query {query} answered differently when asked twice of the same entities. A query is free of clock and "
            + "chance, and a projection sorts what it collects.";

        /// <summary>The message for a query that answered at first and threw when it was asked again.</summary>
        private static string SecondAskThrowingMessage(object query) =>
            $"The query {query} answered when asked and threw when asked again of the same entities. A query is free of "
            + "clock and chance.";
    }

    /// <summary>The given memorizing, whose branches ask each query twice.</summary>
    private sealed class DeterminismVerifyingMemorizing(StrongBox<long> startedWrites, StrongBox<long> finishedWrites, IMemorizing inner)
        : MemorizingEnvelope(() =>
            new DeterminismVerifyingBranch(
                startedWrites,
                finishedWrites,
                inner.NewBranch()
            )
        );

    /// <summary>The given branch, which asks each query twice and counts its writes.</summary>
    private sealed class DeterminismVerifyingBranch(StrongBox<long> startedWrites, StrongBox<long> finishedWrites, IBranch inner)
        : IBranch
    {
        private readonly IGuard writes = new WriteCountingGuard(startedWrites, finishedWrites);

        public IRecall Recall() => new DeterminismVerifyingRecall(startedWrites, finishedWrites, inner.Recall());

        public Task Save<T>(T entity) =>
            writes.Run(async () =>
            {
                await inner.Save(entity);
                return entity;
            });

        public Task Delete<T>(Guid id) =>
            writes.Run(async () =>
            {
                await inner.Delete<T>(id);
                return id;
            });

        public Guid Id<T>(T entity) => inner.Id(entity);

        public Task<OneOf<Committed, Stale>> Commit() => writes.Run(() => CommitNamingAskedAnswers(inner));

        /// <summary>
        /// The outcome of the commit, which names a changed answer once for each time a caller asked for it.
        /// </summary>
        private static async Task<OneOf<Committed, Stale>> CommitNamingAskedAnswers(IBranch branch)
        {
            var outcome = await branch.Commit();
            // Match cannot infer its result from these cases, and it cost 16 bytes more on every commit (#49).
            return outcome is { Value: Stale stale }
                ? stale with { Answers = AskedAnswers(stale.Answers) }
                : outcome;
        }

        /// <summary>Half of the equal answers, rounded up.</summary>
        private static IReadOnlyCollection<ChangedAnswer> AskedAnswers(IReadOnlyCollection<ChangedAnswer> answers) =>
            answers
                .GroupBy(answer => answer)
                // Each query was asked twice, so half of its answers are left out.
                .SelectMany(alike => alike.Take((alike.Count() + 1) / 2))
                .ToList();
    }

    /// <summary>A guard that lets all work run at once and counts each start and each end.</summary>
    private sealed class WriteCountingGuard(StrongBox<long> startedWrites, StrongBox<long> finishedWrites)
        : GuardEnvelope(
            new LambdaGuard(async work =>
            {
                Interlocked.Increment(ref startedWrites.Value);
                try
                {
                    await work();
                }
                finally
                {
                    Interlocked.Increment(ref finishedWrites.Value);
                }
            })
        );
}
