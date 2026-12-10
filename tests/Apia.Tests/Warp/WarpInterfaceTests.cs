using System.Reflection;
using Apia.Query;
using Xunit;

namespace Apia.Tests.Warp;

/// <summary>The warp interfaces and their <c>With</c>, which pair a warp with a query of its own result at build time.</summary>
public sealed class WarpInterfaceTests
{
    [Fact]
    public void AggregateWarp_AnswersAQueryReturningItsOwnResultType() =>
        Assert.Equal(
            typeof(IAggregateQuery<>).MakeGenericType(typeof(IAggregateWarp<,>).GetGenericArguments()[1]),
            typeof(IAggregateWarp<,>).GetGenericArguments()[0].GetGenericParameterConstraints().Single()
        );

    [Fact]
    public void ProjectionWarp_AnswersAQueryReturningItsOwnResultType() =>
        Assert.Equal(
            typeof(IProjectionQuery<>).MakeGenericType(typeof(IProjectionWarp<,>).GetGenericArguments()[1]),
            typeof(IProjectionWarp<,>).GetGenericArguments()[0].GetGenericParameterConstraints().Single()
        );

    [Fact]
    public void With_TakesOnlyAWarpOfAQueryReturningTheSameResultType() =>
        Assert.Empty(
            typeof(WarpSmarts)
                .GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
                .Where(supplying =>
                    supplying.GetGenericArguments()[0]
                        .GetGenericParameterConstraints()
                        .Single()
                        .GetGenericArguments()
                        .Single() != supplying.GetGenericArguments()[1]
                )
                .Select(supplying =>
                    supplying.GetParameters()
                        .Last().ParameterType.Name
                )
        );
}
