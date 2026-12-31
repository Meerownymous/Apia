using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia;

/// <summary>Runs changes on a new branch and commits it: <c>memory.Commit(async branch => …)</c>.</summary>
public static class CommitSmarts
{
#pragma warning disable SNIP1025_InstantiatingSmart

    /// <summary>Commits all changes of the work, or none if the work throws.</summary>
    public static Task<OneOf<Committed, Stale>> Commit(this IMemory memory, Func<IBranch, Task> work) =>
        memory.Memorizing()
            .Commit(work);

    /// <summary>Commits the work's changes and returns its result, or writes nothing if the work throws.</summary>
    public static Task<OneOf<TResult, Stale>> Commit<TResult>(this IMemory memory, Func<IBranch, Task<TResult>> branchAsResult) =>
        memory.Memorizing()
            .Commit(branchAsResult);

    /// <summary>Commits all changes of the work, or throws DBConcurrencyException if the commit is <see cref="Stale"/>.</summary>
    public static Task<Committed> CommitOrThrow(this IMemory memory, Func<IBranch, Task> work) =>
        memory.Memorizing()
            .CommitOrThrow(work);

    /// <summary>Result of the committed work, or a DBConcurrencyException if the commit is <see cref="Stale"/>.</summary>
    public static Task<TResult> CommitOrThrow<TResult>(this IMemory memory, Func<IBranch, Task<TResult>> branchAsResult) =>
        memory.Memorizing()
            .CommitOrThrow(branchAsResult);

    /// <summary>Commits all changes of the work, or none if the work throws.</summary>
    public static Task<OneOf<Committed, Stale>> Commit(this IMemorizing memorizing, Func<IBranch, Task> work) =>
        CommittedChanges(
            memorizing.NewBranch(),
            work
        );

    /// <summary>Commits the work's changes and returns its result, or writes nothing if the work throws.</summary>
    public static Task<OneOf<TResult, Stale>> Commit<TResult>(
        this IMemorizing memorizing, Func<IBranch, Task<TResult>> branchAsResult
    ) =>
        CommitResult(
            memorizing.NewBranch(),
            branchAsResult
        );

    /// <summary>Commits all changes of the work, or throws DBConcurrencyException if the commit is <see cref="Stale"/>.</summary>
    public static Task<Committed> CommitOrThrow(this IMemorizing memorizing, Func<IBranch, Task> work) =>
        CommittedChangesOrThrow(
            memorizing.NewBranch(),
            work
        );

    /// <summary>Result of the committed work, or a DBConcurrencyException if the commit is <see cref="Stale"/>.</summary>
    public static Task<TResult> CommitOrThrow<TResult>(
        this IMemorizing memorizing, Func<IBranch, Task<TResult>> branchAsResult
    ) =>
        CommitResultOrThrow(
            memorizing.NewBranch(),
            branchAsResult
        );

    /// <summary>Same outcome, with <see cref="Conflict"/> instead of <see cref="Stale"/>.</summary>
    public static Task<OneOf<TResult, Conflict>> StaleAsConflict<TResult>(this Task<OneOf<TResult, Stale>> outcome) =>
        outcome.Match(
            OneOf<TResult, Conflict>.FromT0,
            _ => OneOf<TResult, Conflict>.FromT1(new Conflict())
        );

#pragma warning restore SNIP1025_InstantiatingSmart

    private static Task<OneOf<Committed, Stale>> CommittedChanges(IBranch branch, Func<IBranch, Task> work) =>
        work(branch)
            .Then(branch.Commit);

    private static Task<Committed> CommittedChangesOrThrow(IBranch branch, Func<IBranch, Task> work) =>
        work(branch)
            .Then(branch.CommitOrThrow);

    private static async Task<OneOf<TResult, Stale>> CommitResult<TResult>(
        IBranch branch, Func<IBranch, Task<TResult>> branchAsResult
    )
    {
        var result = await branchAsResult(branch);
        return await branch.Commit() is { Value: Stale stale } ? stale : result;
    }

    private static async Task<TResult> CommitResultOrThrow<TResult>(
        IBranch branch, Func<IBranch, Task<TResult>> branchAsResult
    )
    {
        var result = await branchAsResult(branch);
        await branch.CommitOrThrow();
        return result;
    }
}
