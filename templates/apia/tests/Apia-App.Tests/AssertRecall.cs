using Apia;
using Apia.Memory.Store;
using OneOf;
using Xunit.Sdk;

namespace Apia_App.Tests;

/// <summary>Assertions about a recall.</summary>
// An assertion is called on its class, as in xUnit.
#pragma warning disable SNIP1001_StaticClass, SNIP1010_PublicMember
public static class AssertRecall
{
    public static Task<T> Finds<T>(Func<Task<OneOf<T, NotFound>>> read) =>
        read()
            .Match(
                entity => entity,
                missing => throw FailException.ForFailure($"There is no {typeof(T).Name} with the id {missing.Id}.")
            );
}
