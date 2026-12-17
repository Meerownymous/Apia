using System.Data.Common;
using Marten.Internal;
using Marten.Internal.Operations;
using Marten.Linq.Members;
using Marten.Schema;
using Weasel.Postgresql;

namespace Apia.Postgres;

/// <summary>
/// Many documents of one table, upserted in one statement through Marten's own upsert function, each column filled from
/// its document.
/// </summary>
public sealed class ChunkUpsertOperation(IDocumentType mapping, string[] documents, string[] kinds, Guid[] ids)
    : IStorageOperation
{
    // Marten's interface asks for the property; it names the entities whose table is written.
    public Type DocumentType => mapping.DocumentType;

    public void ConfigureCommand(ICommandBuilder builder, IMartenSession session)
    {
        builder.Append(
            $"select {mapping.UpsertFunction.QualifiedName}({Columns(mapping)}doc => d.data, docdotnettype => d.kind, "
            + "docid => d.id, docversion => d.version) from unnest("
        );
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
        builder.Append("::uuid[]) as d(data, kind, id, version)");
    }

    public void Postprocess(DbDataReader reader, IList<Exception> exceptions)
    {
        // The statement answers with a row for each document, which Marten steps past by itself.
    }

    public Task PostprocessAsync(DbDataReader reader, IList<Exception> exceptions, CancellationToken token) =>
        Task.CompletedTask;

    public OperationRole Role() => OperationRole.Other;

    /// <summary>The member as Marten reads it from the column that holds the document.</summary>
    // Marten writes the reading as the right side of an assignment to the column.
    private static string ReadMember(DuplicatedField field) =>
        field.UpdateSqlFragment()
            .Split(" = ", 2)[1];

    /// <summary>The argument of each column, read from the document as Marten reads the member.</summary>
    private static string Columns(IDocumentType mapping) =>
        string.Concat(
            mapping.DuplicatedFields.Select(field =>
                $"arg_{field.ColumnName} => {ReadMember(field)}, "
            )
        );
}
