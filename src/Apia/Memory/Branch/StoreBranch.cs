using System.Collections.Concurrent;
using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Branch.Questions;
using Apia.Memory.Branch.Revisions;
using Apia.Memory.Store;
using Apia.Query;
using OneOf;
// Only the keys of the read revisions count.
using AskedQuestion = (
    Apia.Query.IProjectionQuery<bool> Query,
    Apia.Memory.Branch.IStagings Snapshot,
    System.Collections.Generic.IReadOnlyDictionary<System.Type, bool> ReadRevisions
);

namespace Apia.Memory.Branch;

/// <summary>Branch of stores.</summary>
// A commit that asks its questions again waits for its turn at the guard.
public sealed class StoreBranch(
    IStores stores,
    IIdentities identities,
    IStagings staged,
    IStagings revisions,
    IGuard guard,
    ICommit commit,
    IEnumerable<Guid> revisionIds,
    IShownValues shownValues
)
    : IBranch
{
    // A branch lives for one request, so its collections start as small as possible.
    private readonly IStores revisionNotingStores = new RevisionNotingStores(stores, identities, revisions);
    private readonly ConcurrentStack<AskedQuestion> questions = new();
    private readonly ConcurrentDictionary<Type, Action<IStagings>> renewals = new(1, 2);
    // Branches take the revisions in turn. So two of them renew the same one at once only if more commits run than
    // there are revisions.
    private readonly Lazy<Guid> revisionId = new(revisionIds.First);

    /// <summary>Branch that starts empty and renews a random revision.</summary>
    public StoreBranch(IStores stores, IIdentities identities, IGuard guard, ICommit commit)
        : this(
            stores,
            identities,
            guard,
            commit,
            new RotatedRevisionIds(new RevisionIds()),
            new ReadableValues()
        )
    {
    }

    /// <summary>Branch that starts empty and renews the first of the given revision ids.</summary>
    public StoreBranch(
        IStores stores,
        IIdentities identities,
        IGuard guard,
        ICommit commit,
        IEnumerable<Guid> revisionIds,
        IShownValues shownValues
    )
        : this(
            stores,
            identities,
            new KeyedStagings(identities),
            new KeyedStagings(identities),
            guard,
            commit,
            revisionIds,
            shownValues
        )
    {
    }

    /// <summary>Branch that uses the given stagings and renews a random revision.</summary>
    public StoreBranch(
        IStores stores, IIdentities identities, IStagings staged, IStagings revisions, IGuard guard, ICommit commit
    )
        : this(
            stores,
            identities,
            staged,
            revisions,
            guard,
            commit,
            new RotatedRevisionIds(new RevisionIds()),
            new ReadableValues()
        )
    {
    }

    public IRecall Recall() =>
        new QuestionNotingRecall(
            new AllStoredStagedEntities(stores, staged),
            revisionNotingStores,
            staged,
            shownValues,
            (query, snapshot, readRevisions) => questions.Push((query, snapshot, readRevisions))
        );

    public Task Save<T>(T entity)
    {
        staged.Staging<T>()
            .Save(entity);
        Renew<T>();
        return Task.CompletedTask;
    }

    public Task Delete<T>(Guid id)
    {
        new KnownIdentity<T>(identities)
            .Statement();
        staged.Staging<T>()
            .Delete(id);
        Renew<T>();
        return Task.CompletedTask;
    }

    public Guid Id<T>(T entity) =>
        new IdVerifyingIdentity<T>(identities)
            .Of(entity);

    public async Task<OneOf<Committed, Stale>> Commit()
    {
        var outcome = await Outcome(revisions);
        return await outcome.Match(
            committed => Task.FromResult<OneOf<Committed, Stale>>(committed),
            stale =>
                guard.Run(() =>
                    ConfirmedOutcome(
                        stale,
                        revisions,
                        questions.Reverse()
                            .ToList()
                    )
                )
        );
    }

    /// <summary>Notes that the commit saves a new revision for this kind of entity.</summary>
    private void Renew<T>() =>
        // The revision is staged at the commit. If it was staged earlier, a question would read the staged one, and its
        // stored version would not be noted.
        renewals.TryAdd(
            typeof(T),
            stagings =>
                stagings.Staging<Revision<T>>()
                    .Save(new Revision<T>(revisionId.Value))
        );

    /// <summary>Outcome of writing what is staged, if the revisions still hold.</summary>
    // It does not name the revisions.
    private async Task<OneOf<Committed, Stale>> Outcome(IStagings revisionReads)
    {
        foreach (var renewal in renewals.Values)
            renewal(revisionReads);
        return await commit.Write(new JoinedStagings(staged, revisionReads))
            .Match<Committed, Stale, OneOf<Committed, Stale>>(
                committed =>
                    new Committed(
                        WithoutRevisions(committed.Changes)
                    ),
                stale =>
                    new Stale(
                        WithoutRevisions(stale.Changes)
                    )
            );
    }

    /// <summary>Outcome of a commit that depends on these revisions, checked again if Stale.</summary>
    private async Task<OneOf<Committed, Stale>> RepeatedOutcome(
        IStagings revisionReads,
        IReadOnlyCollection<AskedQuestion> askedQuestions
    )
    {
        var outcome = await Outcome(revisionReads);
        return await outcome.Match(
            committed => Task.FromResult<OneOf<Committed, Stale>>(committed),
            stale => ConfirmedOutcome(stale, revisionReads, askedQuestions)
        );
    }

    /// <summary>Stale outcome with every changed answer, or a new try if nothing read has changed.</summary>
    private async Task<OneOf<Committed, Stale>> ConfirmedOutcome(
        Stale stale,
        IStagings revisionReads,
        IReadOnlyCollection<AskedQuestion> askedQuestions
    )
    {
        var movedRevisions = (
            await revisionReads.Changes(stores)
                .StaleReads()
        ).Select(read => read.Entity)
            .ToHashSet();
        // A question that is not asked again still depends on the revisions it was last answered with. They stay noted,
        // even if a question asked again reads the same entities.
        var nextReads = revisionReads.SharedStagings(
            askedQuestions.Where(question => !IsAffected(question, movedRevisions))
                .SelectMany(question => question.ReadRevisions.Keys)
                .ToHashSet()
        );
        var comparedQuestions = await ComparedQuestions(askedQuestions, movedRevisions, nextReads);
        var changedAnswers = comparedQuestions.Where(compared => !compared.Same)
            .Select(compared => new ChangedAnswer($"{compared.Question.Query}"))
            .ToList();
        return await (
            stale.Changes.Count + changedAnswers.Count > 0
                ? StaleOutcome(stale, changedAnswers)
                : RepeatedOutcome(
                    nextReads,
                    comparedQuestions.Select(compared => compared.Question)
                        .ToList()
                )
        );
    }

    /// <summary>Stale outcome with these changed answers and every changed read.</summary>
    private async Task<OneOf<Committed, Stale>> StaleOutcome(Stale stale, IReadOnlyCollection<ChangedAnswer> changedAnswers) =>
        changedAnswers.Count == 0
            ? stale
            : new Stale(
                await staged.Changes(stores)
                    .StaleReads(),
                changedAnswers
            );

    /// <summary>Every question, and whether its answer is still the same.</summary>
    // Asks only questions whose entities were written.
    private async Task<IReadOnlyCollection<(AskedQuestion Question, bool Same)>> ComparedQuestions(
        IReadOnlyCollection<AskedQuestion> askedQuestions,
        IReadOnlySet<Type> movedRevisions,
        IStagings revisionReads
    )
    {
        var comparedQuestions = new List<(AskedQuestion Question, bool Same)>();
        var currentStores = new RevisionNotingStores(stores, identities, revisionReads);
        foreach (var question in askedQuestions)
            comparedQuestions.Add(
                IsAffected(question, movedRevisions)
                    ? await RepeatedQuestion(question, currentStores)
                    : (question, true)
            );
        return comparedQuestions;
    }

    /// <summary>Question asked again, and whether its answer is still the same.</summary>
    private static async Task<(AskedQuestion Question, bool Same)> RepeatedQuestion(
        AskedQuestion question,
        IStores currentStores
    )
    {
        // Asked again, a query may read other entities than before.
        var readRevisions = new ConcurrentDictionary<Type, bool>(1, 2);
        return (
            (question.Query, question.Snapshot, readRevisions),
            await question.Query.Result(
                new AsRecall(
                    new AllStoredStagedEntities(
                        new ReadRevisionNotingStores(currentStores, revision => readRevisions.TryAdd(revision, true)),
                        question.Snapshot
                    )
                )
            )
        );
    }

    /// <summary>Whether the question read one of these revisions.</summary>
    private static bool IsAffected(AskedQuestion question, IReadOnlySet<Type> movedRevisions) =>
        question.ReadRevisions.Keys.Any(movedRevisions.Contains);

    private static IReadOnlyCollection<Changed> WithoutRevisions(IReadOnlyCollection<Changed> changes) =>
        changes
            .Where(change =>
                !new IsRevision(change.Entity)
                    .Holds()
            ).ToList();
}
