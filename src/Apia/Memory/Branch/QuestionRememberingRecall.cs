using System.Collections.Concurrent;
using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Memory.Vault;
using Apia.Query;

namespace Apia.Memory.Branch;

/// <summary>
/// What a branch gives back: its staged changes over the given stores. Every query that answers itself and every
/// stream of a vault is remembered with its answer, so the commit can ask it again; a warp answers unremembered.
/// </summary>
public sealed class QuestionRememberingRecall(IStores stores, IStagings stagings, IIdentities identities, IWarps warps)
    : IRecall
{
    public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) =>
        warps
            .Results(query, Staged(), new UnscopedConditions())
            .Match(
                results => results,
                _ => Remembered(query)
            );

    public Task<T> Projection<T>(IProjectionQuery<T> query) =>
        warps
            .Result(query, Staged())
            .Match(
                result => result,
                _ => Remembered(query)
            );

    public IVault<T> Vault<T>() =>
        new ValuedVault<T>(
            new TranslatableVault<T>(
                new QuestionRememberingVault<T>(
                    this,
                    Staged()
                        .Vault<T>()
                )
            )
        );

    private async IAsyncEnumerable<T> Remembered<T>(IAggregateQuery<T> query)
    {
        // Read before the query runs, so a commit landing while it runs shows as a write since.
        var commits = await Commits(stores);
        var opened = new ConcurrentBag<Type>();
        var results = await query
            .Results(
                Observed(opened)
            )
            .ToListAsync();
        await Remember(
            new ChangedAnswer($"{query}"),
            new AnswerFingerprint<T>(query.Results),
            new AnswerFingerprint<T>(_ => results.ToAsyncEnumerable()),
            commits,
            opened
        );
        foreach (var result in results)
            yield return result;
    }

    private async Task<T> Remembered<T>(IProjectionQuery<T> query)
    {
        // Read before the query runs, so a commit landing while it runs shows as a write since.
        var commits = await Commits(stores);
        var opened = new ConcurrentBag<Type>();
        var result = await query.Result(
            Observed(opened)
        );
        await Remember(
            new ChangedAnswer($"{query}"),
            new AnswerFingerprint<T>(query.Result),
            new AnswerFingerprint<T>(_ => Task.FromResult(result)),
            commits,
            opened
        );
        return result;
    }

    /// <summary>Remembers a question by the fingerprint of its answer, for the commit to take the query's again.</summary>
    private async Task Remember(
        ChangedAnswer changed,
        IProjectionQuery<string> query,
        IProjectionQuery<string> answer,
        IReadOnlyCollection<TypeCommit> commits,
        IReadOnlyCollection<Type> opened
    ) =>
        stagings.Remember(
            new AskedQuestion(
                changed,
                query.Result,
                await answer.Result(
                    Staged()
                ),
                stagings.Snapshot(),
                identities,
                warps,
                commits,
                opened
            )
        );

    /// <summary>The branch's staged changes over the stores, as a query answering itself reads them.</summary>
    private IRecall Staged() =>
        new AsRecall(
            new StagedVaults(stores, stagings, identities),
            warps
        );

    /// <summary>The staged recall, recording every type opened through it.</summary>
    private IRecall Observed(IProducerConsumerCollection<Type> opened) =>
        new TypeObservingRecall(Staged(), warps, opened);

    /// <summary>Every commit record the stores hold.</summary>
    private static async Task<IReadOnlyCollection<TypeCommit>> Commits(IStores stores) => await
        stores
            .Store<TypeCommit>()
            .All()
            .ToListAsync();
}
