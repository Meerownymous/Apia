using System.Data;
using System.IO.Pipelines;
using Apia.Blobs;
using Marten;
using Npgsql;
using NpgsqlTypes;

namespace Apia.Postgres;

/// <summary>
/// The raw data of a memory's blobs in a table of the memory's schema, one row per bounded part. Raw data is
/// copied in with one statement and streamed back part by part, so no more than a few parts are held in
/// process at once; an open stream holds a connection until it is read to its end or disposed.
/// </summary>
public sealed class PostgresContents(IDocumentStore store) : IContents
{
    private const int Part = 65536;
    private readonly SemaphoreSlim creation = new(1, 1);
    private bool created;

    public async Task Write(Guid location, Stream raw)
    {
        var buffer = new byte[Part];
        // The first part is read ahead of the connection, so a slow upload of a small blob holds none.
        var filled = await Filled(raw, buffer);
        await using var connection = await Opened();
        // Raw data of one part takes one insert; longer raw data streams through one copy statement.
        // Every raw data holds a first part, so empty raw data reads back apart from raw data that is gone.
        if (filled < Part)
            await Insert(
                connection,
                location,
                new ArraySegment<byte>(buffer, 0, filled)
            );
        else
            await Copy(connection, location, raw, buffer);
    }

    public async Task<Stream> Content(Guid location)
    {
        var connection = await Opened();
        try
        {
            return await Streamed(connection, location);
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    public async Task Remove(IReadOnlyCollection<Guid> locations)
    {
        if (locations.Count == 0)
            return;
        try
        {
            await using var connection = await Opened();
            var removal = new NpgsqlCommand($"delete from {Table()} where id = any(@ids)", connection);
            removal.Parameters.AddWithValue("ids", locations.ToArray());
            await removal.ExecuteNonQueryAsync();
        }
        catch (NpgsqlException)
        {
            // Raw data left behind is named by no blob and reached by nobody, as on the other backends.
        }
    }

    /// <summary>The raw data under the location, its parts handed through a pipe that owns the connection from here.</summary>
    private async Task<Stream> Streamed(NpgsqlConnection connection, Guid location)
    {
        var query = new NpgsqlCommand($"select data from {Table()} where id = @id order by part", connection);
        query.Parameters.AddWithValue("id", location);
        var rows = await query.ExecuteReaderAsync(CommandBehavior.SequentialAccess);
        if (!await rows.ReadAsync())
        {
            await rows.DisposeAsync();
            throw new InvalidOperationException(
                $"No raw data lies under {location}: a commit has replaced or deleted the blob it belonged to "
                + "since that blob was read. Read the blob again."
            );
        }
        var pipe = new Pipe(
            new PipeOptions(pauseWriterThreshold: 4 * Part, resumeWriterThreshold: 2 * Part)
        );
        _ = Pump(connection, rows, pipe.Writer);
        return pipe.Reader.AsStream();
    }

    /// <summary>The table of the raw data, in the schema of the store.</summary>
    private string Table() => $"{store.Options.DatabaseSchemaName}.apia_contents";

    /// <summary>A connection of the memory's database, the table created first where it is missing.</summary>
    private async Task<NpgsqlConnection> Opened()
    {
        var connection = store.Storage.Database.CreateConnection();
        await connection.OpenAsync();
        await Ensure(connection);
        return connection;
    }

    private async Task Ensure(NpgsqlConnection connection)
    {
        if (!created)
            await Settle(connection);
    }

    /// <summary>Creates the table once, while no other caller of this memory creates it.</summary>
    private async Task Settle(NpgsqlConnection connection)
    {
        await creation.WaitAsync();
        try
        {
            if (!created)
                await Create(connection);
            created = true;
        }
        finally
        {
            creation.Release();
        }
    }

    /// <summary>Creates the schema and the table, letting another memory's creation of the same stand.</summary>
    private async Task Create(NpgsqlConnection connection)
    {
        try
        {
            await new NpgsqlCommand(
                $"create schema if not exists {store.Options.DatabaseSchemaName}; "
                + $"create table if not exists {Table()} "
                + "(id uuid not null, part integer not null, data bytea not null, primary key (id, part))",
                connection
            )
                .ExecuteNonQueryAsync();
        }
        catch (PostgresException raced) when (
            raced.SqlState is PostgresErrorCodes.UniqueViolation
                or PostgresErrorCodes.DuplicateTable
                or PostgresErrorCodes.DuplicateSchema
        )
        {
        }
    }

    private async Task Insert(NpgsqlConnection connection, Guid location, ArraySegment<byte> data)
    {
        var insertion = new NpgsqlCommand($"insert into {Table()} (id, part, data) values (@id, 0, @data)", connection);
        insertion.Parameters.AddWithValue("id", location);
        insertion.Parameters.Add(
            new NpgsqlParameter<ArraySegment<byte>>("data", NpgsqlDbType.Bytea) { TypedValue = data }
        );
        await insertion.ExecuteNonQueryAsync();
    }

    /// <summary>
    /// Copies the raw data in part by part with one statement, the buffer holding its full first part; no
    /// transaction is held, since nothing names the location yet.
    /// </summary>
    private async Task Copy(NpgsqlConnection connection, Guid location, Stream raw, byte[] buffer)
    {
        await using var import = await connection.BeginBinaryImportAsync(
            $"copy {Table()} (id, part, data) from stdin (format binary)"
        );
        var part = 0;
        var filled = buffer.Length;
        while (filled > 0)
        {
            await import.StartRowAsync();
            await import.WriteAsync(location, NpgsqlDbType.Uuid);
            await import.WriteAsync(part++, NpgsqlDbType.Integer);
            await import.WriteAsync(
                new ArraySegment<byte>(buffer, 0, filled),
                NpgsqlDbType.Bytea
            );
            filled = filled == buffer.Length ? await Filled(raw, buffer) : 0;
        }
        await import.CompleteAsync();
    }

    /// <summary>How many bytes of the raw data fill the buffer, fewer only where the raw data ends.</summary>
    private static async Task<int> Filled(Stream raw, byte[] buffer)
    {
        var filled = 0;
        var read = 1;
        while (filled < buffer.Length && read > 0)
        {
            read = await raw.ReadAsync(
                buffer.AsMemory(filled)
            );
            filled += read;
        }
        return filled;
    }

    /// <summary>Hands the rows' parts to the pipe one by one, ending where its reader stops reading.</summary>
    private static async Task Pump(NpgsqlConnection connection, NpgsqlDataReader rows, PipeWriter pipe)
    {
        try
        {
            var reading = true;
            do
            {
                var part = await rows.GetFieldValueAsync<byte[]>(0);
                reading = !(await pipe.WriteAsync(part)).IsCompleted;
            } while (reading && await rows.ReadAsync());
            await pipe.CompleteAsync();
        }
        catch (Exception broken)
        {
            await pipe.CompleteAsync(broken);
        }
        finally
        {
            await rows.DisposeAsync();
            await connection.DisposeAsync();
        }
    }
}
