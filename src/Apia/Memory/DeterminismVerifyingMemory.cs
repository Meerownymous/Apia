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
/// The given memory, whose recall and every branch of it ask each query twice, and throw where the two answers differ
/// and nothing was written through it beside the asks.
/// </summary>
/// <remarks>
/// Both asks hand the given memory the query as it is, so a warp of it is asked twice as well. An aggregate's answers
/// are compared as a multiset of the results, a projection's as JSON in order. An answer that shows no values, such as
/// a blob, passes. A query that throws the first time throws as it does; one that throws the second time throws an
/// InvalidOperationException naming the query, unless it was cancelled. Where a save, a delete or a commit of a branch
/// of it runs while a query is asked, the first answer passes. A branch notes both asks as questions, and its commit
/// names a changed one as often as it was asked.
/// </remarks>
public sealed class DeterminismVerifyingMemory : MemoryEnvelope
{
    /// <summary>The given memory, verified.</summary>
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
            () => new DeterminismVerifyingBranches(startedWrites, finishedWrites, inner.Branches())
        )
    {
    }

    /// <summary>The given recall, answering each query by asking it twice.</summary>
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

        /// <summary>The one result of the answer.</summary>
        private static async Task<T> Single<T>(Task<List<T>> answer) => (await answer)[0];

        /// <summary>The result as an answer of one.</summary>
        private static async Task<List<T>> Listed<T>(Task<T> result) => [await result];

        /// <summary>Whether no write has run from this call until the function is asked.</summary>
        // Read in this order, equal counts say that no write was on its way at the reading of the first.
        private static Func<bool> QuietSinceNow(StrongBox<long> startedWrites, StrongBox<long> finishedWrites)
        {
            var finishedBefore = Interlocked.Read(ref finishedWrites.Value);
            var startedBefore = Interlocked.Read(ref startedWrites.Value);
            return () =>
                finishedBefore == startedBefore
                    && Interlocked.Read(ref startedWrites.Value) == startedBefore;
        }

        /// <summary>The first of two answers, which agree where nothing was written beside the asks.</summary>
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
        /// The answers of two asks, the first standing for a second ask that throws beside a write; one that throws
        /// without a write is answered by an exception naming the query, a cancellation excepted.
        /// </summary>
        private static async Task<(List<T> First, List<T> Second)> TwoAnswers<T>(Func<bool> quiet, Func<Task<List<T>>> ask, object query)
        {
            var first = await ask();
            var second = first;
            try
            {
                second = await ask();
            }
            catch (Exception failure) when (failure is not OperationCanceledException)
            {
                if (quiet())
                    throw new InvalidOperationException(
                        SecondAskThrowingMessage(query),
                        failure
                    );
            }
            return (first, second);
        }

        /// <summary>Whether both answers show the same values, or the first shows none.</summary>
        private static async Task<bool> AnswersAgree<T>(List<T> first, List<T> second, IRecall recall) =>
            AreSameInstances(first, second)
                || await FingerprintsAgree(first, second, recall);

        /// <summary>Whether both answers hold the very instances, in the same order.</summary>
        private static bool AreSameInstances<T>(List<T> first, List<T> second) =>
            first.Count == second.Count
                && first
                    .Zip(second)
                    .All(pair => ReferenceEquals(pair.First, pair.Second));

        /// <summary>Whether the fingerprints of both answers are equal, or the first differs from its own repeat, as an answer that shows no values does.</summary>
        private static async Task<bool> FingerprintsAgree<T>(List<T> first, List<T> second, IRecall recall)
        {
            var firstFingerprint = await Fingerprint(first, recall);
            var secondFingerprint = await Fingerprint(second, recall);
            // An answer that shows no values gets a fresh fingerprint each time, so one that differs from itself says nothing.
            return firstFingerprint == secondFingerprint
                || firstFingerprint != await Fingerprint(first, recall);
        }

        /// <summary>The fingerprint of the results, the same in whatever order they come.</summary>
        private static Task<UInt128> Fingerprint<T>(List<T> results, IRecall recall) =>
            new AggregateFingerprintQuery<T>(
                new AsAggregateQuery<T>(_ => results.ToAsyncEnumerable())
            ).Result(recall);

        /// <summary>The message of a query whose two answers differ.</summary>
        private static string DifferingAnswersMessage(object query) =>
            $"The query {query} answered differently when asked twice of the same entities. A query is free of clock and "
            + "chance, and a projection sorts what it collects.";

        /// <summary>The message of a query that answered its first ask and threw its second.</summary>
        private static string SecondAskThrowingMessage(object query) =>
            $"The query {query} answered when asked and threw when asked again of the same entities. A query is free of "
            + "clock and chance.";
    }

    /// <summary>The given branches, each verified.</summary>
    private sealed class DeterminismVerifyingBranches(StrongBox<long> startedWrites, StrongBox<long> finishedWrites, IBranches inner)
        : BranchesEnvelope(() =>
            new DeterminismVerifyingBranch(
                startedWrites,
                finishedWrites,
                inner.Branch()
            )
        );

    /// <summary>The given branch, whose recall answers each query by asking it twice, its writes counted.</summary>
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

        /// <summary>The commit of the branch, a changed answer named for every other one the branch noted.</summary>
        private static async Task<OneOf<Committed, Stale>> CommitNamingAskedAnswers(IBranch branch)
        {
            var outcome = await branch.Commit();
            return outcome is { Value: Stale stale }
                ? stale with { Answers = AskedAnswers(stale.Answers) }
                : outcome;
        }

        /// <summary>The answers as often as they were asked of this branch: half of those that are alike, the odd one included.</summary>
        private static IReadOnlyCollection<ChangedAnswer> AskedAnswers(IReadOnlyCollection<ChangedAnswer> answers) =>
            answers
                .GroupBy(answer => answer)
                .SelectMany(alike => alike.Take((alike.Count() + 1) / 2))
                .ToList();
    }

    /// <summary>A guard that lets every work run at once, counting it as it starts and as it finishes.</summary>
    private sealed class WriteCountingGuard(StrongBox<long> startedWrites, StrongBox<long> finishedWrites) : IGuard
    {
        public async Task<TOutcome> Run<TOutcome>(Func<Task<TOutcome>> work)
        {
            Interlocked.Increment(ref startedWrites.Value);
            try
            {
                return await work();
            }
            finally
            {
                Interlocked.Increment(ref finishedWrites.Value);
            }
        }
    }
}
