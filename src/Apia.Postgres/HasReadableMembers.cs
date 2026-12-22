using Marten.Schema;

namespace Apia.Postgres;

/// <summary>The fact that Postgres can fill every column of a member from the document alone.</summary>
public sealed class HasReadableMembers(IDocumentType mapping)
    : FactEnvelope(() =>
        mapping.DuplicatedFields.All(field =>
            !field.OnlyForSearching
                && new IsKeptInColumn(field.Members[^1])
                    .Holds()
                // Marten reads a text without a cast, so a column of another type would refuse it.
                && (field.MemberType != typeof(string) || field.PgType is "varchar" or "text")
        )
    );
