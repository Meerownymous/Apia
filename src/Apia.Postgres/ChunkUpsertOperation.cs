using System.Data.Common;
using Marten.Internal;
using Marten.Internal.Operations;
using Marten.Schema;
using Weasel.Postgresql;

namespace Apia.Postgres;

/// <summary>Many documents of one table, upserted in one statement through Marten's own upsert function.</summary>
public sealed class ChunkUpsertOperation(IDocumentType mapping, string[] documents, string[] kinds, Guid[] ids)
    : IStorageOperation
{
    // Marten's interface asks for the property; it names the entities whose table is written.
    public Type DocumentType => mapping.DocumentType;

    public void ConfigureCommand(ICommandBuilder builder, IMartenSession session)
    {
        builder.Append($"select {mapping.UpsertFunction.QualifiedName}(u.doc, u.kind, u.id, u.version) from unnest(");
        builder.AppendParameter(documents);
        builder.Append("::jsonb[], ");
        builder.AppendParameter(kinds);
        builder.Append("::varchar[], ");
        builder.AppendParameter(ids);
        builder.Append("::uuid[], ");
        builder.AppendParameter(
            ids.Select(_ => Guid.NewGuid())
                .ToArray()
        );
        builder.Append("::uuid[]) as u(doc, kind, id, version)");
    }

    public void Postprocess(DbDataReader reader, IList<Exception> exceptions)
    {
        // The statement answers with a row for each document, which Marten steps past by itself.
    }

    public Task PostprocessAsync(DbDataReader reader, IList<Exception> exceptions, CancellationToken token) =>
        Task.CompletedTask;

    public OperationRole Role() => OperationRole.Other;
}
