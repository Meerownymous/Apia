using System.Data;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;

namespace Apia;

/// <summary>Fluent access to a branch: <c>memory.NewBranch()</c>.</summary>
public static class BranchSmarts
{
    /// <summary>A new branch of this memory.</summary>
    public static IBranch NewBranch(this IMemory memory) => new MemoryBranch(memory);

    /// <summary>
    /// Writes every staged change as one; a commit that is <see cref="Stale"/> throws
    /// <see cref="DBConcurrencyException"/>, with nothing written.
    /// </summary>
    public static Task<Committed> CommitOrThrow(this IBranch branch) =>
        branch.Commit()
            .Match(
                committed => committed,
                stale => throw new DBConcurrencyException(
                    $"Nothing was written, for this changed since the branch read it: {Moved(stale)}."
                )
            );

    /// <summary>The changed entities and answers, named one after the other.</summary>
    private static string Moved(Stale stale) =>
        string.Join(
            ", ",
            stale.Changes.Select(change => $"{change.Entity.Name} {change.Id}")
                .Concat(
                    stale.Answers.Select(answer => answer.Query)
                )
        );
}
