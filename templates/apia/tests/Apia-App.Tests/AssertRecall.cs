using Apia;
using OneOf;
using Replycate;
using Xunit.Sdk;

namespace Apia_App.Tests;

/// <summary>Assertions about a recall.</summary>
// An assertion is called on its class, as in xUnit.
public static class AssertRecall
{
    public static Task<T> Finds<T>(Func<Task<OneOf<T, NoSuch<Guid>>>> read) =>
        read()
            .Match(
                entity => entity,
                missing => throw FailException.ForFailure($"There is no {typeof(T).Name} with the id {missing.Content()}.")
            );
}
