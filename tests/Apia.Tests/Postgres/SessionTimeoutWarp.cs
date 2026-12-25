using Apia.Query;
using Apia.Tests.Query;
using Marten;
using Npgsql;

namespace Apia.Tests.Postgres;

/// <summary>A warp that always counts zero posts, and changes the statement timeout of its session.</summary>
// Before that, it notes the old timeout.
public sealed class SessionTimeoutWarp(IDocumentStore documents, ICollection<string> timeouts)
    : ProjectionWarpEnvelope<PostCountQuery.Terms, int>(
        async (_, _, _) =>
        {
            await using var connection = documents.Storage.Database.CreateConnection();
            await connection.OpenAsync();
            await using (var reading = new NpgsqlCommand("show statement_timeout", connection))
                timeouts.Add($"{await reading.ExecuteScalarAsync()}");
            await using (var setting = new NpgsqlCommand("set statement_timeout = '1234ms'", connection))
                await setting.ExecuteNonQueryAsync();
            return 0;
        }
    );
