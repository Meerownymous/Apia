using Apia;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using OneOf;
using Xunit.Sdk;

namespace Apia_App.Tests;

/// <summary>Assertions about a branch.</summary>
// An assertion is called on its class, as in xUnit.
#pragma warning disable SNIP1001_StaticClass, SNIP1010_PublicMember
public static class AssertBranch
{
    public static Task<T> Commits<T>(Func<Task<OneOf<T, Stale>>> commit) =>
        commit()
            .Match(
                result => result,
                stale => throw FailException.ForFailure(
                    $"Nothing was written, for this changed since the branch read it: {CommaSeparatedChanges(stale)}."
                )
            );

    public static Task<T> Finds<T>(Func<Task<OneOf<T, NotFound>>> read) => AssertRecall.Finds(read);

    private static string CommaSeparatedChanges(Stale stale) =>
        string.Join(
            ", ",
            stale.Changes.Select(change => $"{change.Entity.Name} {change.Id}")
                .Concat(
                    stale.Answers.Select(answer => answer.Query)
                )
        );
}
