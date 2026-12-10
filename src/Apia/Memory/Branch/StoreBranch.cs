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
/// A branch over the given stores, writing through the given commit; a commit that asks its questions again takes a
/// turn of the guard.
/// </summary>
public sealed class StoreBranch(
    IStores stores,
    IIdentities identities,
    IStagings staged,
    IStagings revisions,
    IGuard guard,
    ICommit commit
)
    : IBranch
{
    private readonly IStores noting = new RevisionNotingStores(stores, revisions);
    private readonly ConcurrentQueue<(IProjectionQuery<bool> Question, IStagings Beside)> asked = new();
    private readonly Lazy<Guid> renewed = new(RandomRevisionId);

    /// <summary>The branch that stages its entities under the ids of these identities.</summary>
    public StoreBranch(IStores stores, IIdentities identities, IGuard guard, ICommit commit)
        : this(
            stores,
            identities,
            new KeyedStagings(identities),
            new KeyedStagings(identities),
            guard,
            commit
        )
    {
    }

    public IRecall Recall() =>
        new QuestionNotingRecall(
            new AsRecall(
                new AllStoredAndStagedEntities(stores, staged)
            ),
            noting,
            staged,
            (question, beside) => asked.Enqueue((question, beside))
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
        staged.Staging<T>()
            .Delete(id);
        // An entity without an identity is never stored, and so has no revision to renew.
        identities.Identity<Revision<T>>()
            .Switch(_ => Renew<T>(), _ => { });
        return Task.CompletedTask;
    }

    public async Task<OneOf<Committed, Stale>> Commit()
    {
        var outcome = await Outcome(revisions);
        return await outcome.Match(
            committed => Task.FromResult<OneOf<Committed, Stale>>(committed),
            stale => guard.Outcome(() => ConfirmedOutcome(stale, revisions))
        );
    }

    /// <summary>Saves a revision of the entity.</summary>
    private void Renew<T>() =>
        revisions.Staging<Revision<T>>()
            .Save(
                new Revision<T>(renewed.Value)
            );

    /// <summary>The outcome of what is staged, resting on these revisions, which it leaves unnamed.</summary>
    private async Task<OneOf<Committed, Stale>> Outcome(IStagings rested)
    {
        var outcome = await commit.Outcome(
            new JoinedStagings(staged, rested)
        );
        return outcome.Match<OneOf<Committed, Stale>>(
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
    private async Task<OneOf<Committed, Stale>> RepeatedOutcome(IStagings rested)
    {
        var outcome = await Outcome(rested);
        return await outcome.Match(
            committed => Task.FromResult<OneOf<Committed, Stale>>(committed),
            stale => ConfirmedOutcome(stale, rested)
        );
    }

    /// <summary>
    /// The stale outcome with every changed answer named; where it names nothing, the outcome resting on the revisions
    /// of now.
    /// </summary>
    private async Task<OneOf<Committed, Stale>> ConfirmedOutcome(Stale stale, IStagings rested)
    {
        var moved = await rested.Changes(stores)
            .StaleReads();
        var fresh = moved.Count == 0 ? rested : rested.Snapshot();
        var changed = moved.Count == 0 ? [] : await ChangedAnswers(fresh);
        return await (
            stale.Changes.Count + changed.Count > 0
                ? StaleOutcome(stale, changed)
                : RepeatedOutcome(fresh)
        );
    }

    /// <summary>The stale outcome, naming these answers as well and every read that moved beside them.</summary>
    private async Task<OneOf<Committed, Stale>> StaleOutcome(Stale stale, IReadOnlyCollection<ChangedAnswer> changed) =>
        changed.Count == 0
            ? stale
            : new Stale(
                await staged.Changes(stores)
                    .StaleReads(),
                changed
            );

    /// <summary>The questions answered differently now, the revisions their answers rest on noted in these stagings.</summary>
    private async Task<IReadOnlyCollection<ChangedAnswer>> ChangedAnswers(IStagings fresh)
    {
        var changed = new List<ChangedAnswer>();
        var current = new RevisionNotingStores(stores, fresh);
        foreach (var (question, beside) in asked)
        {
            var recall = new AsRecall(
                new AllStoredAndStagedEntities(current, beside)
            );
            if (!await question.Result(recall))
                changed.Add(
                    new ChangedAnswer($"{question}")
                );
        }
        return changed;
    }

    /// <summary>The changes of everything but revisions.</summary>
    private static IReadOnlyCollection<Changed> WithoutRevisions(IReadOnlyCollection<Changed> changes)
    {
        var revised = new RevisionIds();
        return changes
            .Where(change => !revised.Contains(change.Id))
            .ToList();
    }

    private static Guid RandomRevisionId()
    {
        var ids = new RevisionIds();
        return ids.ElementAt(
            Random.Shared.Next(ids.Count)
        );
    }
}
