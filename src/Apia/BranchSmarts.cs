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
    /// Writes all staged changes together, or throws <see cref="DBConcurrencyException"/> if the commit is <see
    /// cref="Stale"/>.
    /// </summary>
    public static Task<Committed> CommitOrThrow(this IBranch branch) =>
        branch.Commit()
            .Match(
                committed => committed,
                stale => throw new DBConcurrencyException(
                    $"Nothing was written, for this changed since the branch read it: {Moved(stale)}."
                )
            );

    /// <summary>The names of the changed entities and answers, separated by commas.</summary>
    private static string Moved(Stale stale) =>
        string.Join(
            ", ",
            stale.Changes.Select(change => $"{change.Entity.Name} {change.Id}")
                .Concat(
                    stale.Answers.Select(answer => answer.Query)
                )
        );
}
