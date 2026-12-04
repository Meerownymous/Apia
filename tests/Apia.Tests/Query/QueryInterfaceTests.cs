using Apia.Memory;
using Apia.Query;
using Xunit;

namespace Apia.Tests.Query;

/// <summary>
/// The query interfaces themselves: one member each, answering from the recall they are handed, and a
/// result type the recall's own signature takes from the query, so that a mismatched pair is a build
/// error, caught before anything ships.
/// </summary>
public sealed class QueryInterfaceTests
{
    [Fact]
    public void AggregateQuery_ProducesItsResultsFromARecall()
        => Assert.Equal(
            typeof(IRecall),
            typeof(IAggregateQuery<>).GetMethods().Single().GetParameters().Single().ParameterType);

    [Fact]
    public void ProjectionQuery_ProducesItsResultFromARecall()
        => Assert.Equal(
            typeof(IRecall),
            typeof(IProjectionQuery<>).GetMethods().Single().GetParameters().Single().ParameterType);

    [Fact]
    public void Aggregate_StreamsTheTypeItsQueryDeclares()
    {
        var aggregate = typeof(IRecall).GetMethods().Single(member => member.Name == nameof(IRecall.Aggregate));
        Assert.Equal(
            aggregate.GetParameters().Single().ParameterType.GetGenericArguments().Single(),
            aggregate.ReturnType.GetGenericArguments().Single());
    }

    [Fact]
    public void Projection_ReturnsTheTypeItsQueryDeclares()
    {
        var projection = typeof(IRecall).GetMethods().Single(member => member.Name == nameof(IRecall.Projection));
        Assert.Equal(
            projection.GetParameters().Single().ParameterType.GetGenericArguments().Single(),
            projection.ReturnType.GetGenericArguments().Single());
    }
}
