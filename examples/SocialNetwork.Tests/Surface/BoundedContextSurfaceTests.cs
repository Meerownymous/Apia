using System.Reflection;
using Apia.Memory;
using Apia.Memory.Branch;
using SocialNetwork.UseCases;
using Xunit;

namespace SocialNetwork.Tests.Surface;

/// <summary>A use case is handed the branches of one bounded context at most, and the whole memory of none.</summary>
public sealed class BoundedContextSurfaceTests
{
    [Fact]
    public void UseCase_WritesIntoOneMemoryAtMost() =>
        Assert.DoesNotContain(
            typeof(IUseCase<,>)
                .Assembly
                .GetTypes()
                .SelectMany(declared => declared.GetConstructors()),
            constructor => WritableCount(constructor) > 1
        );

    /// <summary>How many memories the constructor is handed to write into.</summary>
    private static int WritableCount(ConstructorInfo constructor) =>
        constructor.GetParameters()
            .Count(parameter => parameter.ParameterType == typeof(IBranches) || parameter.ParameterType == typeof(IMemory));
}
