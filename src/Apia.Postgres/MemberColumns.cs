using Apia.Memory.Store;
using Marten.Linq.Members;
using Marten.Schema;

namespace Apia.Postgres;

/// <summary>
/// The name of each column that holds a member, with the SQL that reads the member from <c>data</c> as Marten fills it.
/// </summary>
public sealed class MemberColumns(IDocumentType mapping) : ReadOnlyCollectionEnvelope<(string Name, string Value)>(() =>
    mapping.DuplicatedFields.Select(field => (field.ColumnName.ToLowerInvariant(), Bounded(field)))
        .ToArray()
)
{
    /// <summary>The member, the least and the last day read as the infinities that Npgsql writes for them.</summary>
    private static string Bounded(DuplicatedField field) =>
        field.MemberType == typeof(DateOnly) || field.MemberType == typeof(DateOnly?)
            ? $"case {Filled(field)} when '0001-01-01'::date then '-infinity'::date "
                + $"when '9999-12-31'::date then 'infinity'::date else {Filled(field)} end"
            : Filled(field);

    /// <summary>The member, or its default where the document leaves it out.</summary>
    // A document of a sibling subclass has no such member, and a serializer may leave a default out. Marten fills both.
    private static string Filled(DuplicatedField field) =>
        // Within a member that is null itself, Marten fills null.
        field.Members.Length == 1
            ? $"coalesce({Read(field)}, {Default(field.MemberType)})"
            : Read(field);

    /// <summary>What .NET gives a member that nothing has set.</summary>
    private static string Default(Type named) =>
        named switch
        {
            _ when named == typeof(Guid) => $"'{Guid.Empty}'::uuid",
            _ when named == typeof(bool) => "false",
            _ when named == typeof(DateOnly) => "'0001-01-01'::date",
            _ when named == typeof(int) || named == typeof(long) || named == typeof(decimal) => "0",
            _ => "null"
        };

    /// <summary>The member as Marten reads it from the column that holds the document.</summary>
    // Marten writes the reading as the right side of an assignment to the column.
    private static string Read(DuplicatedField field) =>
        field.UpdateSqlFragment()
            .Split(" = ", 2)[1];
}
