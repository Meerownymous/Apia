using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Postgres;

public sealed class IsUpsertedDirectlyTests
{
    [Fact]
    public void Holds_ForAPlainDocument() =>
        Assert.True(
            new IsDirectForPost(_ => { })
                .Holds()
        );

    [Fact]
    public void Holds_WhereTheDocumentFillsAColumn() =>
        Assert.True(
            new IsDirectForPost(options =>
                options.Schema.For<Post>()
                    .Duplicate(post => post.AuthorId)
            ).Holds()
        );

    [Fact]
    public void Holds_ForASoftDeletedDocument() =>
        Assert.True(
            new IsDirectForPost(options =>
                options.Schema.For<Post>()
                    .SoftDeleted()
            ).Holds()
        );

    [Fact]
    public void Holds_ForTheDocumentOfATenant() =>
        Assert.True(
            new IsDirectForPost(options =>
                options.Schema.For<Post>()
                    .MultiTenanted()
            ).Holds()
        );

    [Fact]
    public void Holds_WhereAMemberPartsTheTable() =>
        Assert.True(
            new IsDirectForPost(options =>
                options.Schema.For<Post>()
                    .PartitionOn(post => post.AuthorId, partitions => partitions.ByHash("first", "second"))
            ).Holds()
        );

    [Fact]
    public void Fails_WhereMartenComparesTheVersion() =>
        Assert.False(
            new IsDirectForPost(options =>
                options.Schema.For<Post>()
                    .UseOptimisticConcurrency(true)
            ).Holds()
        );

    [Fact]
    public void Fails_WhereMartenCountsRevisions() =>
        Assert.False(
            new IsDirectForPost(options =>
                options.Schema.For<Post>()
                    .UseNumericRevisions(true)
            ).Holds()
        );

    [Fact]
    public void Fails_WhereDeletedRowsHaveAPartition() =>
        Assert.False(
            new IsDirectForPost(options =>
                options.Schema.For<Post>()
                    .SoftDeletedWithPartitioning()
            ).Holds()
        );

    [Fact]
    public void Fails_WhereMartenKeepsTheTimeOfCreation() =>
        Assert.False(
            new IsDirectForPost(options =>
                options.Schema.For<Post>()
                    .Metadata(metadata => metadata.CreatedAt.Enabled = true)
            ).Holds()
        );

    [Fact]
    public void Fails_WhereMartenKeepsHeaders() =>
        Assert.False(
            new IsDirectForPost(options =>
                options.Schema.For<Post>()
                    .Metadata(metadata => metadata.Headers.Enabled = true)
            ).Holds()
        );

    [Fact]
    public void Fails_WhereMartenKeepsACorrelation() =>
        Assert.False(
            new IsDirectForPost(options =>
                options.Schema.For<Post>()
                    .Metadata(metadata => metadata.CorrelationId.Enabled = true)
            ).Holds()
        );

    [Fact]
    public void Fails_WhereMartenKeepsACause() =>
        Assert.False(
            new IsDirectForPost(options =>
                options.Schema.For<Post>()
                    .Metadata(metadata => metadata.CausationId.Enabled = true)
            ).Holds()
        );

    [Fact]
    public void Fails_WhereMartenKeepsTheUser() =>
        Assert.False(
            new IsDirectForPost(options =>
                options.Schema.For<Post>()
                    .Metadata(metadata => metadata.LastModifiedBy.Enabled = true)
            ).Holds()
        );

    [Fact]
    public void Fails_WhereTheTableHasNoClassName() =>
        Assert.False(
            new IsDirectForPost(options =>
                options.Schema.For<Post>()
                    .Metadata(metadata => metadata.DotNetType.Enabled = false)
            ).Holds()
        );

    [Fact]
    public void Fails_WhereAColumnHoldsATime() =>
        Assert.False(
            new IsDirectForPost(options =>
                options.Schema.For<Post>()
                    .Duplicate(post => post.CreatedAt)
            ).Holds()
        );
}
