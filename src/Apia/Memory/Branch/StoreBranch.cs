using System.Collections.Concurrent;
using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Branch.Questions;
using Apia.Memory.Branch.Revisions;
using Apia.Memory.Store;
using Apia.Query;
using OneOf;

namespace Apia.Memory.Branch;

/// <summary>
/// A branch over the given stores, writing through the commit; a commit that asks its questions again takes a turn of
/// the guard.
/// </summary>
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
    // A branch lives for one request, so what it keeps begins as small as it can.
    private readonly IStores revisionNotingStores = new RevisionNotingStores(stores, identities, revisions);
    private readonly ConcurrentStack<(IProjectionQuery<bool> Question, IStagings Snapshot)> questions = new();
    private readonly ConcurrentDictionary<Type, Action<IStagings>> renewals = new(1, 2);
    // Branches that take their revisions in turn renew the same one at once only where more commits run than there are
    // revisions.
    private readonly Lazy<Guid> revisionId = new(revisionIds.First);

    /// <summary>The branch that stages its entities under the ids of these identities.</summary>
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

    /// <summary>The branch that renews the first of the revision ids.</summary>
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

    /// <summary>The branch over these stagings that renews a revision picked at random.</summary>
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

    /// <summary>Saves a revision of the entity along with the commit.</summary>
    // Staged ahead of a question, the revision would be read as saved, and its stored version go unnoted.
    private void Renew<T>() =>
        renewals.TryAdd(
            typeof(T),
            stagings =>
                stagings.Staging<Revision<T>>()
                    .Save(
                        new Revision<T>(revisionId.Value)
                    )
        );

    /// <summary>The outcome of what is staged, resting on these revisions, which it leaves unnamed.</summary>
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

    /// <summary>The outcome resting on these revisions, confirmed where it is Stale.</summary>
    private async Task<OneOf<Committed, Stale>> RepeatedOutcome(IStagings revisionReads)
    {
        var outcome = await Outcome(revisionReads);
        return await outcome.Match(
            committed => Task.FromResult<OneOf<Committed, Stale>>(committed),
            stale => ConfirmedOutcome(stale, revisionReads)
        );
    }

    /// <summary>
    /// The stale outcome with every changed answer named; where it names nothing, the outcome resting on the revisions
    /// of now.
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

    /// <summary>The stale outcome, naming these answers as well and every read that moved beside them.</summary>
    private async Task<OneOf<Committed, Stale>> StaleOutcome(Stale stale, IReadOnlyCollection<ChangedAnswer> changedAnswers) =>
        changedAnswers.Count == 0
            ? stale
            : new Stale(
                await staged.Changes(stores)
                    .StaleReads(),
                changedAnswers
            );

    /// <summary>The questions answered differently now, their revisions noted in these stagings.</summary>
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

    /// <summary>The changes of everything but revisions.</summary>
    private static IReadOnlyCollection<Changed> WithoutRevisions(IReadOnlyCollection<Changed> changes) =>
        changes
            .Where(change =>
                !new IsRevision(change.Entity)
                    .Holds()
            ).ToList();
}
