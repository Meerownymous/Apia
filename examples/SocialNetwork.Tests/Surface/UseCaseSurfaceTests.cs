using Apia.Memory;
using Apia.Memory.Branch;
using SocialNetwork.UseCases;
using Xunit;

namespace SocialNetwork.Tests.Surface;

/// <summary>A use case is handed the branches or the recall of the memory, once at most, and never the whole memory.</summary>
public sealed class UseCaseSurfaceTests
{
    [Fact]
    public void UseCase_IsHandedTheBranchesOrTheRecallOnceAtMost() =>
        Assert.DoesNotContain(
            UseCases()
                .SelectMany(useCase => useCase.GetConstructors()),
            constructor =>
                constructor.GetParameters()
                    .Count(parameter => parameter.ParameterType == typeof(IBranches) || parameter.ParameterType == typeof(IRecall)) > 1
        );

    [Fact]
    public void UseCase_IsHandedNoMemory() =>
        Assert.DoesNotContain(
            UseCases()
                .SelectMany(useCase => useCase.GetConstructors())
                .SelectMany(constructor => constructor.GetParameters()),
            parameter => parameter.ParameterType == typeof(IMemory)
        );

    /// <summary>The use cases of the social network.</summary>
    private static IEnumerable<Type> UseCases() =>
        typeof(IUseCase<,>)
            .Assembly
            .GetTypes()
            .Where(declared =>
                declared.GetInterfaces()
                    .Any(contract => contract.IsGenericType && contract.GetGenericTypeDefinition() == typeof(IUseCase<,>))
            );
}
