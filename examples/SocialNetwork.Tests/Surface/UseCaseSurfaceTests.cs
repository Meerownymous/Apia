using Apia.Memory;
using Apia.Memory.Branch;
using SocialNetwork.UseCases;
using Xunit;

namespace SocialNetwork.Tests.Surface;

/// <summary>
/// A use case takes the memorizing or the recall once at most, and a memory only to run another use case within scopes.
/// </summary>
public sealed class UseCaseSurfaceTests
{
    [Fact]
    public void UseCase_IsHandedTheBranchesOrTheRecallOnceAtMost() =>
        Assert.DoesNotContain(
            UseCases()
                .SelectMany(useCase => useCase.GetConstructors()),
            constructor =>
                constructor.GetParameters()
                    .Count(parameter => parameter.ParameterType == typeof(IMemorizing) || parameter.ParameterType == typeof(IRecall)) > 1
        );

    [Fact]
    public void UseCase_IsHandedNoMemory() =>
        Assert.DoesNotContain(
            UseCases()
                .Where(useCase => !TakesUseCaseOfMemory(useCase))
                .SelectMany(useCase => useCase.GetConstructors())
                .SelectMany(constructor => constructor.GetParameters()),
            parameter => parameter.ParameterType == typeof(IMemory)
        );

    /// <summary>Whether the use case takes a function that makes another use case of a memory.</summary>
    private static bool TakesUseCaseOfMemory(Type useCase) =>
        useCase.GetConstructors()
            .SelectMany(constructor => constructor.GetParameters())
            .Select(parameter => parameter.ParameterType)
            .Any(parameter =>
                parameter.IsGenericType
                && parameter.GetGenericTypeDefinition() == typeof(Func<,>)
                && parameter.GetGenericArguments()[0] == typeof(IMemory)
                && IsUseCase(parameter.GetGenericArguments()[1])
            );

    /// <summary>Whether the declared interface is a use case, for any wish and outcome.</summary>
    private static bool IsUseCase(Type declared) =>
        declared.IsGenericType && declared.GetGenericTypeDefinition() == typeof(IUseCase<,>);

    /// <summary>The use cases of the social network.</summary>
    private static IEnumerable<Type> UseCases() =>
        typeof(IUseCase<,>)
            .Assembly
            .GetTypes()
            .Where(declared =>
                declared.GetInterfaces()
                    .Any(IsUseCase)
            );
}
