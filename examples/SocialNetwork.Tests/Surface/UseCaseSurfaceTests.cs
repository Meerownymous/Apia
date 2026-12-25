using Apia.Memory;
using Apia.Memory.Branch;
using Xunit;

namespace SocialNetwork.Tests.Surface;

/// <summary>Tests that a use case takes at most one memorizing or recall.</summary>
// Only a use case that runs another one within scopes takes a whole memory.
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
