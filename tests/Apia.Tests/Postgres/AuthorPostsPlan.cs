using Apia.Tests.Entities;
using JasperFx;
using Marten;

namespace Apia.Tests.Postgres;

/// <summary>The plan for the posts of the author, as a memory with an index by author asks for them.</summary>
public sealed class AuthorPostsPlan(string connection, string schema, Guid authorId) : IPlan
{
    public async Task<string> Text()
    {
        using var documents = new ExampleDocumentStore(
            connection,
            schema,
            options =>
            {
                options.AutoCreateSchemaObjects = AutoCreate.None;
                options.Policies.ForAllDocuments(mapping =>
                {
                    // Marten asks the policy for documents of its own as well.
                    if (mapping.DocumentType == typeof(Post))
                        mapping.DuplicateField(nameof(Post.AuthorId))
                            .ColumnName = "member_author_id";
                });
            }
        );
        await using var session = documents.QuerySession();
        return await new StatementPlan(
            connection,
            session.Query<Post>()
                .Where(post => post.AuthorId == authorId)
                .ToCommand()
        ).Text();
    }
}
