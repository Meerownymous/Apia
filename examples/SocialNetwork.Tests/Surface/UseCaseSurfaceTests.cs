using Apia.Memory;
using Apia.Memory.Branch;
using SocialNetwork.UseCases;
using Xunit;

namespace SocialNetwork.Tests.Surface;

/// <summary>
/// A use case takes the memorizing or the recall once at most, and the memory where it runs another use case in a
/// narrowed one.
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
                .Where(useCase => !RunsAnotherUseCase(useCase))
                .SelectMany(useCase => useCase.GetConstructors())
                .SelectMany(constructor => constructor.GetParameters()),
            parameter => parameter.ParameterType == typeof(IMemory)
        );

    /// <summary>Whether the use case is handed a function that makes another use case of a memory.</summary>
    private static bool RunsAnotherUseCase(Type useCase) =>
        useCase.GetConstructors()
            .SelectMany(constructor => constructor.GetParameters())
            .Select(parameter => parameter.ParameterType)
            .Any(parameter =>
                parameter.IsGenericType
                && parameter.GetGenericTypeDefinition() == typeof(Func<,>)
                && parameter.GetGenericArguments()[0] == typeof(IMemory)
                && IsUseCase(parameter.GetGenericArguments()[1])
            );

    /// <summary>Whether the declared is the interface of a use case, of any wish and outcome.</summary>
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
