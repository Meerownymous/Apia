using System.Data;
using System.IO.Pipelines;
using Apia.Blobs;
using Marten;
using Npgsql;

namespace Apia.Postgres;

/// <summary>
/// The raw data of a memory's blobs in a table of the memory's schema, one row per bounded part. Raw data is
/// written in a transaction of its own and streamed back part by part, so no more than a few parts are held
/// in process at once.
/// </summary>
public sealed class PostgresContents(IDocumentStore store) : IContents
{
    private const int Part = 65536;
    private readonly string table = $"{store.Options.DatabaseSchemaName}.apia_contents";
    private readonly SemaphoreSlim creation = new(1, 1);
    private bool created;

    public async Task Write(Guid location, Stream raw)
    {
        await using var connection = await Opened();
        await using var transaction = await connection.BeginTransactionAsync();
        var buffer = new byte[Part];
        var part = 0;
        int filled;
        // Every raw data holds a first part, so empty raw data reads back apart from raw data that is gone.
        do
        {
            filled = await Filled(raw, buffer);
            await Inserted(connection, location, part++, buffer.AsMemory(0, filled).ToArray());
        } while (filled == Part);
        await transaction.CommitAsync();
    }

    public async Task<Stream> Content(Guid location)
    {
        var connection = await Opened();
        var query = new NpgsqlCommand($"select data from {table} where id = @id order by part", connection);
        query.Parameters.AddWithValue("id", location);
        var rows = await query.ExecuteReaderAsync(CommandBehavior.SequentialAccess);
        if (!await rows.ReadAsync())
        {
            await rows.DisposeAsync();
            await connection.DisposeAsync();
            throw new InvalidOperationException(
                $"No raw data lies under {location}: a commit has replaced or deleted the blob it belonged to "
                + "since that blob was read. Read the blob again.");
        }
        var pipe = new Pipe(new PipeOptions(pauseWriterThreshold: 4 * Part, resumeWriterThreshold: 2 * Part));
        _ = Pumped(connection, rows, pipe.Writer);
        return pipe.Reader.AsStream();
    }

    public async Task Remove(IReadOnlyCollection<Guid> locations)
    {
        if (locations.Count == 0)
            return;
        await using var connection = await Opened();
        var removal = new NpgsqlCommand($"delete from {table} where id = any(@ids)", connection);
        removal.Parameters.AddWithValue("ids", locations.ToArray());
        await removal.ExecuteNonQueryAsync();
    }

    /// <summary>A connection of the memory's database, the table created first where it is missing.</summary>
    private async Task<NpgsqlConnection> Opened()
    {
        var connection = store.Storage.Database.CreateConnection();
        await connection.OpenAsync();
        await Ensured(connection);
        return connection;
    }

    private async Task Ensured(NpgsqlConnection connection)
    {
        if (created)
            return;
        await creation.WaitAsync();
        try
        {
            if (created)
                return;
            await Created(connection);
            created = true;
        }
        finally
        {
            creation.Release();
        }
    }

    /// <summary>Creates the schema and the table, letting another memory's creation of the same stand.</summary>
    private async Task Created(NpgsqlConnection connection)
    {
        try
        {
            await new NpgsqlCommand(
                    $"create schema if not exists {store.Options.DatabaseSchemaName}; "
                    + $"create table if not exists {table} "
                    + "(id uuid not null, part integer not null, data bytea not null, primary key (id, part))",
                    connection)
                .ExecuteNonQueryAsync();
        }
        catch (PostgresException raced) when (
            raced.SqlState is PostgresErrorCodes.UniqueViolation
                or PostgresErrorCodes.DuplicateTable
                or PostgresErrorCodes.DuplicateSchema)
        {
        }
    }

    private async Task Inserted(NpgsqlConnection connection, Guid location, int part, byte[] data)
    {
        var insertion = new NpgsqlCommand($"insert into {table} (id, part, data) values (@id, @part, @data)", connection);
        insertion.Parameters.AddWithValue("id", location);
        insertion.Parameters.AddWithValue("part", part);
        insertion.Parameters.AddWithValue("data", data);
        await insertion.ExecuteNonQueryAsync();
    }

    /// <summary>How many bytes of the raw data fill the buffer, fewer only where the raw data ends.</summary>
    private static async Task<int> Filled(Stream raw, byte[] buffer)
    {
        var filled = 0;
        int read;
        while (filled < buffer.Length && (read = await raw.ReadAsync(buffer.AsMemory(filled))) > 0)
            filled += read;
        return filled;
    }

    /// <summary>Hands the rows' parts to the pipe one by one, ending where its reader stops reading.</summary>
    private static async Task Pumped(NpgsqlConnection connection, NpgsqlDataReader rows, PipeWriter pipe)
    {
        try
        {
            do
            {
                if ((await pipe.WriteAsync(await rows.GetFieldValueAsync<byte[]>(0))).IsCompleted)
                    break;
            } while (await rows.ReadAsync());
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
