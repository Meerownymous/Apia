using Apia.Test.Shared;
using Apia.Tests.Entities;
using JasperFx;
using Marten;

namespace Apia.Tests.Postgres;

/// <summary>The steps of the plan in which Postgres reads the posts of an author.</summary>
// The author has a column of its own.
public sealed class AuthorPostsPlan(string connection, string schema, Guid authorId)
    : EnumerableEnvelope<string>(
        Steps(connection, schema, authorId)
    )
{
    private static IEnumerable<string> Steps(string connection, string schema, Guid authorId)
    {
        using var documents = new ExampleDocumentStore(
            connection,
            schema,
            options =>
            {
                options.AutoCreateSchemaObjects = AutoCreate.None;
                options.Schema.For<Post>()
                    .DocumentAlias("post_ab04df70");
                options.Policies.ForAllDocuments(mapping =>
                {
                    // Marten applies the policy to its own documents too.
                    if (mapping.DocumentType == typeof(Post))
                        mapping.DuplicateField(nameof(Post.AuthorId))
                            .ColumnName = "member_author_id";
                });
            }
        );
        using var session = documents.QuerySession();
        foreach (
            var step in
                new StatementPlan(
                    connection,
                    session.Query<Post>()
                        .Where(post => post.AuthorId == authorId)
                        .ToCommand()
                )
        )
            yield return step;
    }
}
