using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia;

/// <summary>Runs a block of changes on a new branch and commits it: <c>memory.Commit(async branch => …)</c>.</summary>
public static class CommitSmarts
{
    /// <summary>Writes what the work changes as one; work that throws writes nothing.</summary>
    public static Task<OneOf<Committed, Stale>> Commit(this IMemory memory, Func<IBranch, Task> work) =>
        memory.Memorizing()
            .Commit(work);

    /// <summary>Writes what the work changes as one and gives its result; work that throws writes nothing.</summary>
    public static Task<OneOf<TResult, Stale>> Commit<TResult>(this IMemory memory, Func<IBranch, Task<TResult>> branchAsResult) =>
        memory.Memorizing()
            .Commit(branchAsResult);

    /// <summary>Writes what the work changes as one; a <see cref="Stale"/> commit throws DBConcurrencyException.</summary>
    public static Task<Committed> CommitOrThrow(this IMemory memory, Func<IBranch, Task> work) =>
        memory.Memorizing()
            .CommitOrThrow(work);

    /// <summary>
    /// Writes what the work changes as one and gives its result; a <see cref="Stale"/> commit throws
    /// DBConcurrencyException.
    /// </summary>
    public static Task<TResult> CommitOrThrow<TResult>(this IMemory memory, Func<IBranch, Task<TResult>> branchAsResult) =>
        memory.Memorizing()
            .CommitOrThrow(branchAsResult);

    /// <summary>Writes what the work changes as one; work that throws writes nothing.</summary>
    public static Task<OneOf<Committed, Stale>> Commit(this IMemorizing memorizing, Func<IBranch, Task> work) =>
        CommittedChanges(
            memorizing.NewBranch(),
            work
        );

    /// <summary>Writes what the work changes as one and gives its result; work that throws writes nothing.</summary>
    public static Task<OneOf<TResult, Stale>> Commit<TResult>(
        this IMemorizing memorizing, Func<IBranch, Task<TResult>> branchAsResult
    ) =>
        CommittedResult(
            memorizing.NewBranch(),
            branchAsResult
        );

    /// <summary>Writes what the work changes as one; a <see cref="Stale"/> commit throws DBConcurrencyException.</summary>
    public static Task<Committed> CommitOrThrow(this IMemorizing memorizing, Func<IBranch, Task> work) =>
        CommittedChangesOrThrow(
            memorizing.NewBranch(),
            work
        );

    /// <summary>
    /// Writes what the work changes as one and gives its result; a <see cref="Stale"/> commit throws
    /// DBConcurrencyException.
    /// </summary>
    public static Task<TResult> CommitOrThrow<TResult>(
        this IMemorizing memorizing, Func<IBranch, Task<TResult>> branchAsResult
    ) =>
        CommittedResultOrThrow(
            memorizing.NewBranch(),
            branchAsResult
        );

    /// <summary>The changes of the work, committed.</summary>
    private static Task<OneOf<Committed, Stale>> CommittedChanges(IBranch branch, Func<IBranch, Task> work) =>
        work(branch)
            .Then(branch.Commit);

    /// <summary>The changes of the work, committed or thrown out.</summary>
    private static Task<Committed> CommittedChangesOrThrow(IBranch branch, Func<IBranch, Task> work) =>
        work(branch)
            .Then(branch.CommitOrThrow);

    /// <summary>The result of the work, whose changes are committed.</summary>
    private static async Task<OneOf<TResult, Stale>> CommittedResult<TResult>(
        IBranch branch, Func<IBranch, Task<TResult>> branchAsResult
    )
    {
        var result = await branchAsResult(branch);
        // Match cannot infer its result from these cases.
#pragma warning disable STRICT1022
        return await branch.Commit() is { Value: Stale stale } ? stale : result;
#pragma warning restore STRICT1022
    }

    /// <summary>The result of the work, whose changes are committed or thrown out.</summary>
    private static async Task<TResult> CommittedResultOrThrow<TResult>(
        IBranch branch, Func<IBranch, Task<TResult>> branchAsResult
    )
    {
        var result = await branchAsResult(branch);
        await branch.CommitOrThrow();
        return result;
    }
}
