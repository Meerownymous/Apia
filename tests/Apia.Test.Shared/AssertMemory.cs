using Apia.Memory.Branch.Commit;
using OneOf;
using Replycate;

namespace Apia.Test.Shared;

/// <summary>Assertions about a memory.</summary>
// An assertion is called on its class, as in xUnit.
public static class AssertMemory
{
    public static Task<T> Commits<T>(Func<Task<OneOf<T, Stale>>> commit) => AssertBranch.Commits(commit);

    public static Task<T> Finds<T>(Func<Task<OneOf<T, NoSuch<Guid>>>> read) => AssertRecall.Finds(read);
}
