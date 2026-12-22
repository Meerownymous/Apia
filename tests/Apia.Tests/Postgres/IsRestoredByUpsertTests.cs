using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Postgres;

public sealed class IsRestoredByUpsertTests
{
    [Fact]
    public void Holds_ForAPlainDocument() =>
        Assert.True(
            new IsRestoredForPost(_ => { })
                .Holds()
        );

    [Fact]
    public void Holds_WhereTheDocumentFillsAColumn() =>
        Assert.True(
            new IsRestoredForPost(options =>
                options.Schema.For<Post>()
                    .Duplicate(post => post.AuthorId)
            ).Holds()
        );

    [Fact]
    public void Fails_WhereAListenerLooksForTheDocuments() =>
        Assert.False(
            new IsRestoredForPost(options =>
                options.Listeners.Add(
                    new IdleSessionListener()
                )
            ).Holds()
        );

    [Fact]
    public void Fails_WhereMartenComparesTheVersion() =>
        Assert.False(
            new IsRestoredForPost(options =>
                options.Schema.For<Post>()
                    .UseOptimisticConcurrency(true)
            ).Holds()
        );

    [Fact]
    public void Fails_WhereMartenCountsRevisions() =>
        Assert.False(
            new IsRestoredForPost(options =>
                options.Schema.For<Post>()
                    .UseNumericRevisions(true)
            ).Holds()
        );

    [Fact]
    public void Fails_WhereDeletedRowsHaveAPartition() =>
        Assert.False(
            new IsRestoredForPost(options =>
                options.Schema.For<Post>()
                    .SoftDeletedWithPartitioning()
            ).Holds()
        );

    [Fact]
    public void Fails_WhereMartenKeepsTheTimeOfCreation() =>
        Assert.False(
            new IsRestoredForPost(options =>
                options.Schema.For<Post>()
                    .Metadata(metadata => metadata.CreatedAt.Enabled = true)
            ).Holds()
        );

    [Fact]
    public void Fails_WhereMartenKeepsHeaders() =>
        Assert.False(
            new IsRestoredForPost(options =>
                options.Schema.For<Post>()
                    .Metadata(metadata => metadata.Headers.Enabled = true)
            ).Holds()
        );

    [Fact]
    public void Fails_WhereMartenKeepsACorrelation() =>
        Assert.False(
            new IsRestoredForPost(options =>
                options.Schema.For<Post>()
                    .Metadata(metadata => metadata.CorrelationId.Enabled = true)
            ).Holds()
        );

    [Fact]
    public void Fails_WhereMartenKeepsACause() =>
        Assert.False(
            new IsRestoredForPost(options =>
                options.Schema.For<Post>()
                    .Metadata(metadata => metadata.CausationId.Enabled = true)
            ).Holds()
        );

    [Fact]
    public void Fails_WhereMartenKeepsTheUser() =>
        Assert.False(
            new IsRestoredForPost(options =>
                options.Schema.For<Post>()
                    .Metadata(metadata => metadata.LastModifiedBy.Enabled = true)
            ).Holds()
        );

    [Fact]
    public void Fails_WhereTheTableHasNoClassName() =>
        Assert.False(
            new IsRestoredForPost(options =>
                options.Schema.For<Post>()
                    .Metadata(metadata => metadata.DotNetType.Enabled = false)
            ).Holds()
        );

    [Fact]
    public void Fails_WhereAColumnHoldsATime() =>
        Assert.False(
            new IsRestoredForPost(options =>
                options.Schema.For<Post>()
                    .Duplicate(post => post.CreatedAt)
            ).Holds()
        );

    [Fact]
    public void Fails_WhereAColumnHoldsATextAsJson() =>
        Assert.False(
            new IsRestoredForPost(options =>
                options.Schema.For<Post>()
                    .Duplicate(post => post.Content, "jsonb")
            ).Holds()
        );
}
