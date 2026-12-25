using System.Collections.Concurrent;
using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Branch.Questions;
using Apia.Memory.Branch.Revisions;
using Apia.Memory.Store;
using Apia.Query;
using OneOf;

namespace Apia.Memory.Branch;

/// <summary>A branch that reads from stores and writes through a commit.</summary>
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
    private readonly ConcurrentStack<(IProjectionQuery<bool> Question, IStagings Snapshot)> questions = new();
    private readonly ConcurrentDictionary<Type, Action<IStagings>> renewals = new(1, 2);
    // Branches take the revisions in turn. So two of them renew the same one at once only if more commits run than
    // there are revisions.
    private readonly Lazy<Guid> revisionId = new(revisionIds.First);

    /// <summary>A branch whose entities get their ids from the given identities.</summary>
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

    /// <summary>A branch that renews the first of the given revision ids.</summary>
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

    /// <summary>A branch that uses the given stagings and renews a random revision.</summary>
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
            (question, snapshot) => questions.Push((question, snapshot))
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
            stale => guard.Run(() => ConfirmedOutcome(stale, revisions))
        );
    }

    /// <summary>Notes that the commit has to save a new revision for this kind of entity.</summary>
    private void Renew<T>() =>
        // The revision is staged at the commit. If it was staged earlier, a question would read the staged one, and its
        // stored version would not be noted.
        renewals.TryAdd(
            typeof(T),
            stagings =>
                stagings.Staging<Revision<T>>()
                    .Save(
                        new Revision<T>(revisionId.Value)
                    )
        );

    /// <summary>The outcome of writing what is staged, if the revisions still hold.</summary>
    // The outcome does not name the revisions.
    private async Task<OneOf<Committed, Stale>> Outcome(IStagings revisionReads)
    {
        foreach (var renewal in renewals.Values)
            renewal(revisionReads);
        return await commit.Write(
            new JoinedStagings(staged, revisionReads)
        ).Match<Committed, Stale, OneOf<Committed, Stale>>(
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

    /// <summary>The outcome of a commit that depends on these revisions, checked again if it is Stale.</summary>
    private async Task<OneOf<Committed, Stale>> RepeatedOutcome(IStagings revisionReads)
    {
        var outcome = await Outcome(revisionReads);
        return await outcome.Match(
            committed => Task.FromResult<OneOf<Committed, Stale>>(committed),
            stale => ConfirmedOutcome(stale, revisionReads)
        );
    }

    /// <summary>
    /// The stale outcome with every changed answer named, or a new try if nothing that was read has changed.
    /// </summary>
    private async Task<OneOf<Committed, Stale>> ConfirmedOutcome(Stale stale, IStagings revisionReads)
    {
        var movedReads = await revisionReads.Changes(stores)
            .StaleReads();
        var renewedReads = movedReads.Count == 0 ? revisionReads : new KeyedStagings(identities);
        var changedAnswers = movedReads.Count == 0 ? [] : await ChangedAnswers(renewedReads);
        return await (
            stale.Changes.Count + changedAnswers.Count > 0
                ? StaleOutcome(stale, changedAnswers)
                : RepeatedOutcome(renewedReads)
        );
    }

    /// <summary>The stale outcome with these changed answers and every changed read named.</summary>
    private async Task<OneOf<Committed, Stale>> StaleOutcome(Stale stale, IReadOnlyCollection<ChangedAnswer> changedAnswers) =>
        changedAnswers.Count == 0
            ? stale
            : new Stale(
                await staged.Changes(stores)
                    .StaleReads(),
                changedAnswers
            );

    /// <summary>The questions whose answers are different now.</summary>
    // Asking them again notes the current revisions in the given stagings.
    private async Task<IReadOnlyCollection<ChangedAnswer>> ChangedAnswers(IStagings revisionReads)
    {
        var changedAnswers = new List<ChangedAnswer>();
        var currentStores = new RevisionNotingStores(stores, identities, revisionReads);
        foreach (var (question, snapshot) in questions.Reverse())
        {
            if (!await question.Result(
                new AsRecall(
                    new AllStoredStagedEntities(currentStores, snapshot)
                )
            ))
                changedAnswers.Add(
                    new ChangedAnswer($"{question}")
                );
        }
        return changedAnswers;
    }

    /// <summary>The changes without those of revisions.</summary>
    private static IReadOnlyCollection<Changed> WithoutRevisions(IReadOnlyCollection<Changed> changes) =>
        changes
            .Where(change =>
                !new IsRevision(change.Entity)
                    .Holds()
            ).ToList();
}
