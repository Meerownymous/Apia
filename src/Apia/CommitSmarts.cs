using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia;

/// <summary>Runs a block of changes on a new branch and commits it: <c>memory.Commit(async branch => …)</c>.</summary>
public static class CommitSmarts
{
    /// <summary>Commits all changes of the work together, or none if the work throws.</summary>
    public static Task<OneOf<Committed, Stale>> Commit(this IMemory memory, Func<IBranch, Task> work) =>
        memory.Memorizing()
            .Commit(work);

    /// <summary>
    /// Commits all changes of the work together and gives its result, or writes nothing if the work throws.
    /// </summary>
    public static Task<OneOf<TResult, Stale>> Commit<TResult>(this IMemory memory, Func<IBranch, Task<TResult>> branchAsResult) =>
        memory.Memorizing()
            .Commit(branchAsResult);

    /// <summary>
    /// Commits all changes of the work together, and throws DBConcurrencyException if the commit is <see
    /// cref="Stale"/>.
    /// </summary>
    public static Task<Committed> CommitOrThrow(this IMemory memory, Func<IBranch, Task> work) =>
        memory.Memorizing()
            .CommitOrThrow(work);

    /// <summary>
    /// Commits all changes of the work and gives its result, and throws DBConcurrencyException if the commit is <see
    /// cref="Stale"/>.
    /// </summary>
    public static Task<TResult> CommitOrThrow<TResult>(this IMemory memory, Func<IBranch, Task<TResult>> branchAsResult) =>
        memory.Memorizing()
            .CommitOrThrow(branchAsResult);

    /// <summary>Commits all changes of the work together, or none if the work throws.</summary>
    public static Task<OneOf<Committed, Stale>> Commit(this IMemorizing memorizing, Func<IBranch, Task> work) =>
        CommittedChanges(
            memorizing.NewBranch(),
            work
        );

    /// <summary>
    /// Commits all changes of the work together and gives its result, or writes nothing if the work throws.
    /// </summary>
    public static Task<OneOf<TResult, Stale>> Commit<TResult>(
        this IMemorizing memorizing, Func<IBranch, Task<TResult>> branchAsResult
    ) =>
        CommittedResult(
            memorizing.NewBranch(),
            branchAsResult
        );

    /// <summary>
    /// Commits all changes of the work together, and throws DBConcurrencyException if the commit is <see
    /// cref="Stale"/>.
    /// </summary>
    public static Task<Committed> CommitOrThrow(this IMemorizing memorizing, Func<IBranch, Task> work) =>
        CommittedChangesOrThrow(
            memorizing.NewBranch(),
            work
        );

    /// <summary>
    /// Commits all changes of the work and gives its result, and throws DBConcurrencyException if the commit is <see
    /// cref="Stale"/>.
    /// </summary>
    public static Task<TResult> CommitOrThrow<TResult>(
        this IMemorizing memorizing, Func<IBranch, Task<TResult>> branchAsResult
    ) =>
        CommittedResultOrThrow(
            memorizing.NewBranch(),
            branchAsResult
        );

    /// <summary>The outcome of committing the changes of the work.</summary>
    private static Task<OneOf<Committed, Stale>> CommittedChanges(IBranch branch, Func<IBranch, Task> work) =>
        work(branch)
            .Then(branch.Commit);

    /// <summary>The commit of the work's changes, which throws if it is Stale.</summary>
    private static Task<Committed> CommittedChangesOrThrow(IBranch branch, Func<IBranch, Task> work) =>
        work(branch)
            .Then(branch.CommitOrThrow);

    /// <summary>The result of the work, or Stale if its changes could not be committed.</summary>
    private static async Task<OneOf<TResult, Stale>> CommittedResult<TResult>(
        IBranch branch, Func<IBranch, Task<TResult>> branchAsResult
    )
    {
        var result = await branchAsResult(branch);
        return await branch.Commit() is { Value: Stale stale } ? stale : result;
    }

    /// <summary>The result of the work, which throws if the commit is Stale.</summary>
    private static async Task<TResult> CommittedResultOrThrow<TResult>(
        IBranch branch, Func<IBranch, Task<TResult>> branchAsResult
    )
    {
        var result = await branchAsResult(branch);
        await branch.CommitOrThrow();
        return result;
    }
}
