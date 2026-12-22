using Apia.Memory;
using Apia.Memory.Branch;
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
            new AllUseCases()
                .SelectMany(useCase => useCase.GetConstructors()),
            constructor =>
                constructor.GetParameters()
                    .Count(parameter => parameter.ParameterType == typeof(IMemorizing) || parameter.ParameterType == typeof(IRecall)) > 1
        );

    [Fact]
    public void UseCase_IsHandedNoMemory() =>
        Assert.DoesNotContain(
            new AllUseCases()
                .Where(useCase =>
                    !new WrapsUseCase(useCase)
                        .Holds()
                ).SelectMany(useCase => useCase.GetConstructors())
                .SelectMany(constructor => constructor.GetParameters()),
            parameter => parameter.ParameterType == typeof(IMemory)
        );
}
