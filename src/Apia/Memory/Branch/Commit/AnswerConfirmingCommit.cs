using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Branch.Commit;

/// <summary>
/// The given commit over confirmed answers: every question that rests on a type written since is asked again over the
/// given stores beforehand, and where one is answered differently the outcome is Stale. Where the commit finds a type
/// written in between, the questions are asked again and the commit follows once more, within a turn of the guard.
/// </summary>
public sealed class AnswerConfirmingCommit(IStores stores, IGuard guard, ICommit inner)
    : CommitEnvelope(async staged =>
    {
        var outcome = await ConfirmedOutcome(staged, stores, inner);
        return await (
            WasOvertaken(outcome)
                ? guard.Outcome(() => RepeatedOutcome(staged, stores, inner))
                : Task.FromResult(outcome)
        );
    })
{
    /// <summary>The commit that asks overtaken questions again one commit at a time.</summary>
    public AnswerConfirmingCommit(IStores stores, ICommit inner)
        : this(
            stores,
            new ProcessGuard(
                new SemaphoreSlim(1, 1)
            ),
            inner
        )
    {
    }

    /// <summary>The outcome over confirmed answers, tried as often as it is overtaken.</summary>
    private static async Task<OneOf<Committed, Stale>> RepeatedOutcome(IStagings staged, IStores stores, ICommit commit)
    {
        var outcome = await ConfirmedOutcome(staged, stores, commit);
        while (WasOvertaken(outcome))
            outcome = await ConfirmedOutcome(staged, stores, commit);
        return outcome;
    }

    /// <summary>The outcome of the commit where every answer holds, Stale where one changed.</summary>
    private static async Task<OneOf<Committed, Stale>> ConfirmedOutcome(IStagings staged, IStores stores, ICommit commit)
    {
        var changed = await ChangedAnswers(
            staged.Questions(),
            stores
        );
        return await (
            changed.Count > 0
                ? StaleOutcome(staged, stores, changed)
                : AttemptedOutcome(staged, stores, commit)
        );
    }

    /// <summary>The outcome of the commit, one that names moved reads naming the changed answers as well.</summary>
    private static async Task<OneOf<Committed, Stale>> AttemptedOutcome(IStagings staged, IStores stores, ICommit commit)
    {
        var outcome = await commit.Outcome(staged);
        return await outcome.Match(
            committed => Task.FromResult<OneOf<Committed, Stale>>(committed),
            stale => stale.Changes.Count == 0
                ? Task.FromResult<OneOf<Committed, Stale>>(stale)
                : AnswerNamingOutcome(stale, staged, stores)
        );
    }

    /// <summary>The stale outcome, naming the changed answers beside its reads.</summary>
    private static async Task<OneOf<Committed, Stale>> AnswerNamingOutcome(Stale stale, IStagings staged, IStores stores) =>
        new Stale(
            stale.Changes,
            await ChangedAnswers(
                staged.Questions(),
                stores
            )
        );

    /// <summary>The outcome that names these answers and the reads that moved beside them.</summary>
    private static async Task<OneOf<Committed, Stale>> StaleOutcome(
        IStagings staged,
        IStores stores,
        IReadOnlyCollection<ChangedAnswer> changed
    ) =>
        new Stale(
            await staged.Changes(stores)
                .StaleReads(),
            changed
        );

    /// <summary>The questions that are answered differently over these stores.</summary>
    private static async Task<IReadOnlyCollection<ChangedAnswer>> ChangedAnswers(
        IReadOnlyCollection<IQuestion> questions,
        IStores stores
    )
    {
        var changed = new List<ChangedAnswer>();
        var versions = questions.Count == 0
            ? new List<TypeVersion>()
            : await stores
                .Store<TypeVersion>()
                .All()
                .ToListAsync();
        foreach (var question in questions)
            (await question.Confirmation(stores, versions))
                .Switch(_ => { }, changed.Add);
        return changed;
    }

    /// <summary>Whether the outcome is Stale naming nothing: types were written, and no answer is known to have changed.</summary>
    private static bool WasOvertaken(OneOf<Committed, Stale> outcome) =>
        outcome.Match(
            _ => false,
            stale => stale.Changes.Count + stale.Answers.Count == 0
        );
}
