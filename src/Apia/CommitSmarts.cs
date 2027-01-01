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

    /// <summary>Commits all changes of the work, or gives the answer if the commit is <see cref="Stale"/>.</summary>
    public static Task<OneOf<Committed, TAnswer>> CommitOr<TAnswer>(
        this IMemory memory, Func<IBranch, Task> work, TAnswer answer
    ) =>
        memory.Memorizing()
            .CommitOr(work, answer);

    /// <summary>Commits the work's changes and returns its result, or the answer if the commit is <see cref="Stale"/>.</summary>
    public static Task<OneOf<TResult, TAnswer>> CommitOr<TResult, TAnswer>(
        this IMemory memory, Func<IBranch, Task<TResult>> branchAsResult, TAnswer answer
    ) =>
        memory.Memorizing()
            .CommitOr(branchAsResult, answer);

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

    /// <summary>Commits all changes of the work, or gives the answer if the commit is <see cref="Stale"/>.</summary>
    public static Task<OneOf<Committed, TAnswer>> CommitOr<TAnswer>(
        this IMemorizing memorizing, Func<IBranch, Task> work, TAnswer answer
    ) =>
        memorizing.Commit(work)
            .Match(OneOf<Committed, TAnswer>.FromT0, _ => answer);

    /// <summary>Commits the work's changes and returns its result, or the answer if the commit is <see cref="Stale"/>.</summary>
    public static Task<OneOf<TResult, TAnswer>> CommitOr<TResult, TAnswer>(
        this IMemorizing memorizing, Func<IBranch, Task<TResult>> branchAsResult, TAnswer answer
    ) =>
        memorizing.Commit(branchAsResult)
            .Match(OneOf<TResult, TAnswer>.FromT0, _ => answer);

#pragma warning restore SNIP1025_InstantiatingSmart

    private static Task<OneOf<Committed, Stale>> CommittedChanges(IBranch branch, Func<IBranch, Task> work) =>
        work(branch)
            .Then(branch.Commit);

    private static async Task<OneOf<TResult, Stale>> CommitResult<TResult>(
        IBranch branch, Func<IBranch, Task<TResult>> branchAsResult
    )
    {
        var result = await branchAsResult(branch);
        return await branch.Commit() is { Value: Stale stale } ? stale : result;
    }
}
