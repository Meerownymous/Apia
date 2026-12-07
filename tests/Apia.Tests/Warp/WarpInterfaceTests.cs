using System.Reflection;
using Apia.Composition;
using Apia.Query;
using Xunit;

namespace Apia.Tests.Warp;

/// <summary>The warp interfaces and their <c>With</c>, which pair a warp with a query of its own result type at build time and name the types its statement reads.</summary>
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
    public void AggregateWarp_NamesTheEntityTypesItsStatementReads() =>
        Assert.Equal(
            typeof(IEnumerable<Type>),
            typeof(IAggregateWarp<,>)
                .GetMethods()
                .Single(member => member.Name == nameof(IAggregateWarp<IAggregateQuery<object>, object>.ReadTypes))
                .ReturnType
        );

    [Fact]
    public void ProjectionWarp_NamesTheEntityTypesItsStatementReads() =>
        Assert.Equal(
            typeof(IEnumerable<Type>),
            typeof(IProjectionWarp<,>)
                .GetMethods()
                .Single(member => member.Name == nameof(IProjectionWarp<IProjectionQuery<object>, object>.ReadTypes))
                .ReturnType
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
