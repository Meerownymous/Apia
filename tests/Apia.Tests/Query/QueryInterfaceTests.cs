using Apia.Memory;
using Apia.Query;
using Xunit;

namespace Apia.Tests.Query;

/// <summary>Tests that a query answers from a recall, with a result that the compiler checks.</summary>
public sealed class QueryInterfaceTests
{
    [Fact]
    public void AggregateQuery_ProducesItsResultsFromARecall() =>
        Assert.Equal(
            typeof(IRecall),
            typeof(IAggregateQuery<>)
                .GetMethods()
                .Single(member => member.Name == nameof(IAggregateQuery<object>.Results) && !member.IsGenericMethod)
                .GetParameters()
                .Single()
                .ParameterType
        );

    [Fact]
    public void ProjectionQuery_ProducesItsResultFromARecall() =>
        Assert.Equal(
            typeof(IRecall),
            typeof(IProjectionQuery<>)
                .GetMethods()
                .Single(member => member.Name == nameof(IProjectionQuery<object>.Result) && !member.IsGenericMethod)
                .GetParameters()
                .Single()
                .ParameterType
        );

    [Fact]
    public void Aggregate_StreamsWhatItsQueryDeclares()
    {
        var aggregate = typeof(IRecall).GetMethods().Single(member => member.Name == nameof(IRecall.Aggregate));
        Assert.Equal(
            aggregate.GetParameters()
                .Single().ParameterType
                .GetGenericArguments()
                .Single(),
            aggregate.ReturnType.GetGenericArguments()
                .Single()
        );
    }

    [Fact]
    public void Projection_ReturnsWhatItsQueryDeclares()
    {
        var projection = typeof(IRecall).GetMethods().Single(member => member.Name == nameof(IRecall.Projection));
        Assert.Equal(
            projection.GetParameters()
                .Single().ParameterType
                .GetGenericArguments()
                .Single(),
            projection.ReturnType.GetGenericArguments()
                .Single()
        );
    }
}
