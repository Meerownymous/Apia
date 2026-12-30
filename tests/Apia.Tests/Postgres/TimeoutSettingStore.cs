using Apia.Memory.Store;
using Apia.Tests.Entities;
using Marten;
using Npgsql;

namespace Apia.Tests.Postgres;

/// <summary>Store of posts that changes the statement timeout of the session at each write.</summary>
// It notes the old timeout first.
public sealed class TimeoutSettingStore(IDocumentSession session, ICollection<string> timeouts, IStore<Post> inner)
    : StoreEnvelope<Post>(
        inner.Entity,
        inner.Versions,
        inner.All,
        inner.Matching,
        async (saved, removed, reads) =>
        {
            await using (var reading = new NpgsqlCommand("show statement_timeout", session.Connection))
                timeouts.Add($"{await reading.ExecuteScalarAsync()}");
            await using (var setting = new NpgsqlCommand("set statement_timeout = '1234ms'", session.Connection))
                await setting.ExecuteNonQueryAsync();
            await inner.Write(saved, removed, reads);
        }
    );
