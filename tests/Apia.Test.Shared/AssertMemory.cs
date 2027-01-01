using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Test.Shared;

/// <summary>Assertions about a memory.</summary>
// An assertion is called on its class, as in xUnit.
#pragma warning disable SNIP1001_StaticClass, SNIP1010_PublicMember
public static class AssertMemory
{
    public static Task<T> Commits<T>(Func<Task<OneOf<T, Stale>>> commit) => AssertBranch.Commits(commit);

    public static Task<T> Finds<T>(Func<Task<OneOf<T, NotFound>>> read) => AssertRecall.Finds(read);
}
