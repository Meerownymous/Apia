using System.Reflection;
using Apia.Composition;
using Apia.Query;
using Xunit;

namespace Apia.Tests.Override;

/// <summary>The override interfaces and their <c>With</c>, which pair an override with a query of its own result type at build time.</summary>
public sealed class OverrideInterfaceTests
{
    [Fact]
    public void AggregateOverride_AnswersAQueryReturningItsOwnResultType()
        => Assert.Equal(
            typeof(IAggregateQuery<>).MakeGenericType(typeof(IAggregateOverride<,>).GetGenericArguments()[1]),
            typeof(IAggregateOverride<,>).GetGenericArguments()[0].GetGenericParameterConstraints().Single());

    [Fact]
    public void ProjectionOverride_AnswersAQueryReturningItsOwnResultType()
        => Assert.Equal(
            typeof(IProjectionQuery<>).MakeGenericType(typeof(IProjectionOverride<,>).GetGenericArguments()[1]),
            typeof(IProjectionOverride<,>).GetGenericArguments()[0].GetGenericParameterConstraints().Single());

    [Fact]
    public void With_TakesOnlyAnOverrideOfAQueryReturningTheSameResultType()
        => Assert.Empty(
            typeof(OverrideSmarts)
                .GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
                .Where(supplying =>
                    supplying.GetGenericArguments()[0].GetGenericParameterConstraints().Single()
                        .GetGenericArguments().Single() != supplying.GetGenericArguments()[1])
                .Select(supplying => supplying.GetParameters().Last().ParameterType.Name));
}
