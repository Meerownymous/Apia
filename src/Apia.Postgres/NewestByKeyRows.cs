using Apia.Memory.Entities;
using Apia.Query;
using Marten.Schema;
using Npgsql;

namespace Apia.Postgres;

/// <summary>For each key, the rows after the start and those that may be the newest until then.</summary>
// Postgres rounds a moment to a microsecond. So the rows within a microsecond of the start are all here.
public sealed class NewestByKeyRows<T>(
    IRows rows,
    IDocumentType mapping,
    NewestByKeyTerms<T> terms,
    Guid[] leftOutIds
) : RowsEnvelope(async parameters =>
{
    parameters.Add(new NpgsqlParameter("asked_keys", terms.Keys));
    parameters.Add(
        new NpgsqlParameter(
            "until",
            WholeMicrosecondBefore(terms.Start)
        )
    );
    parameters.Add(new NpgsqlParameter("left_out_ids", leftOutIds));
    return Statement(
        await rows.Source(parameters),
        new IndexExpressions(
            mapping,
            [.. new EntityMembers(terms.Key.Body), .. new EntityMembers(terms.Moment.Body)]
        ).ToArray()
    );
})
{
    private static DateTimeOffset WholeMicrosecondBefore(DateTimeOffset start) =>
        new(
            Math.Max(
                start.UtcTicks - start.UtcTicks % TimeSpan.TicksPerMicrosecond - TimeSpan.TicksPerMicrosecond,
                0
            ),
            TimeSpan.Zero
        );

    private static string Statement(string rows, string[] expressions) =>
        $"""
        (
            select found.*
            from unnest(@asked_keys) as asked(asked_key)
            cross join lateral (
                (
                    select d.* from {rows} d
                    where {expressions[0]} = asked.asked_key
                        and {expressions[1]} <= @until and d.id <> all(@left_out_ids)
                    order by {expressions[1]} desc
                    fetch first 1 rows with ties
                )
                union all
                (
                    select d.* from {rows} d
                    where {expressions[0]} = asked.asked_key
                        and {expressions[1]} > @until and d.id <> all(@left_out_ids)
                )
            ) found
        )
        """;
}
