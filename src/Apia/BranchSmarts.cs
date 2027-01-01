using System.Data;
using Apia.Memory;
using Apia.Memory.Blobs;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;

namespace Apia;

/// <summary>Fluent access to a branch: <c>memory.NewBranch()</c>.</summary>
public static class BranchSmarts
{
    /// <summary>New branch of this memory.</summary>
    public static IBranch NewBranch(this IMemory memory) => new NewBranch(memory);

    /// <summary>
    /// Writes all staged changes, or throws <see cref="DBConcurrencyException"/> if the commit is <see cref="Stale"/>.
    /// </summary>
    // It returns a Task, and none of our classes is a Task.
#pragma warning disable SNIP1025_InstantiatingSmart
    public static Task<Committed> CommitOrThrow(this IBranch branch) =>
        branch.Commit()
            .Match(
                committed => committed,
                stale => throw new DBConcurrencyException(
                    $"Nothing was written, for this changed since the branch read it: {CommaSeparatedChanges(stale)}."
                )
            );

    /// <summary>Saves raw data with its details.</summary>
    public static Task SaveBlob<TDetails>(this IBranch branch, TDetails details, IContent content) =>
        branch.Save<IBlob<TDetails>>(new AsBlob<TDetails>(details, content));

    /// <summary>Saves the raw data of a stream with its details.</summary>
    public static Task SaveBlob<TDetails>(this IBranch branch, TDetails details, Stream raw) =>
        branch.SaveBlob(details, new GivenContent(raw));
#pragma warning restore SNIP1025_InstantiatingSmart

    private static string CommaSeparatedChanges(Stale stale) =>
        string.Join(
            ", ",
            stale.Changes.Select(change => $"{change.Entity.Name} {change.Id}")
                .Concat(
                    stale.Answers.Select(answer => answer.Query)
                )
        );
}
