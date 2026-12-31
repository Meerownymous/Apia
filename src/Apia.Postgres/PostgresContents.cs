using System.Data;
using System.IO.Pipelines;
using System.Runtime.CompilerServices;
using Apia.Memory.Blobs;
using Marten;
using Npgsql;
using NpgsqlTypes;

namespace Apia.Postgres;

/// <summary>Contents in a Postgres table.</summary>
// An open stream uses one connection until it is closed.
public sealed class PostgresContents : ContentsEnvelope
{
    private const int PART_BYTES = 64 * 1024;
    private const int DEFAULT_POOL_SIZE = 20;
    private const int WHOLE_PART_BYTES = PART_BYTES * (int.MaxValue / PART_BYTES);

    /// <summary>Contents in a schema, using connections from the function.</summary>
    public PostgresContents(Func<NpgsqlConnection> connection, Func<string> schema)
        : this(
            new ContentsTable(
                connection,
                schema,
                new SemaphoreSlim(1, 1),
                new StrongBox<bool>()
            )
        )
    {
    }

    public PostgresContents(IDocumentStore store)
        : this(new Lazy<IDocumentStore>(() => store))
    {
    }

    /// <summary>Contents in the schema of a Marten store that is created on first use.</summary>
    public PostgresContents(Lazy<IDocumentStore> store)
        : this(
            () => store.Value.Storage.Database.CreateConnection(),
            () => store.Value.Options.DatabaseSchemaName
        )
    {
    }

    /// <summary>Contents in a schema of the database, with their own connection pool.</summary>
    // The pool size only counts if the connection string doesn't set one.
    public PostgresContents(string connection, string schema, int poolSize = DEFAULT_POOL_SIZE)
        : this(
            new Lazy<NpgsqlDataSource>(() =>
                NpgsqlDataSource.Create(
                    WithPoolSize(connection, poolSize)
                )
            ),
            schema
        )
    {
    }

    private PostgresContents(Lazy<NpgsqlDataSource> database, string schema)
        : this(
            () => database.Value.CreateConnection(),
            () => schema
        )
    {
    }

    private PostgresContents(ContentsTable table)
        : base(
            (location, raw) => WriteInParts(table, location, raw),
            location => SeekableStream(table, location),
            (location, size) =>
                new SizeVerifyingUpload(
                    new PostgresUpload(table, location, size),
                    size
                ),
            locations => locations.Count == 0 ? Task.CompletedTask : RemoveIgnoringFailure(table, locations)
        )
    {
    }

    private static string WithPoolSize(string connection, int poolSize)
    {
        var settings = new NpgsqlConnectionStringBuilder(connection);
        if (!settings.ShouldSerialize("Maximum Pool Size"))
            settings.MaxPoolSize = Math.Max(poolSize, settings.MinPoolSize);
        return settings.ConnectionString;
    }

    private static async Task WriteInParts(ContentsTable table, Guid location, Stream raw)
    {
        var buffer = new byte[PART_BYTES];
        var filledBytes = await FilledLength(raw, buffer);
        await using var connection = await OpenWithTable(table);
        await WriteFilled(
            table,
            connection,
            location,
            raw,
            buffer,
            filledBytes
        );
    }

    private static Task WriteFilled(
        ContentsTable table, NpgsqlConnection connection, Guid location, Stream raw, byte[] buffer, int filledBytes
    ) =>
        filledBytes < PART_BYTES
            ? Insert(
                table,
                connection,
                location,
                new ArraySegment<byte>(buffer, 0, filledBytes)
            )
            : CopyInParts(table, connection, location, raw, buffer);

    private static async Task<Stream> SeekableStream(ContentsTable table, Guid location)
    {
        var first = await StreamedFromPart(table, location, 0);
        return new ReopeningStream(
            first.Length,
            first.Data,
            position => StreamedFromPosition(table, location, first.UploadPartBytes, position)
        );
    }

    private static async Task<Stream> StreamedFromPosition(ContentsTable table, Guid location, int uploadPartBytes, long position)
    {
        var offset = position % uploadPartBytes;
        var found = await StreamedFromPart(
            table,
            location,
            (int)(position / uploadPartBytes * RowsPerPart(uploadPartBytes) + offset / PART_BYTES)
        );
        await found.Data.ReadExactlyAsync(
            new byte[offset % PART_BYTES]
        );
        return found.Data;
    }

    private static long RowsPerPart(int uploadPartBytes) => ((long)uploadPartBytes + PART_BYTES - 1) / PART_BYTES;

    private static async Task RemoveIgnoringFailure(ContentsTable table, IReadOnlyCollection<Guid> locations)
    {
        try
        {
            await using var connection = await OpenWithTable(table);
            var removal = new NpgsqlCommand(
                $"delete from {QualifiedTableName(table)} where id = any(@ids); "
                + $"delete from {UploadsTableName(table)} where id = any(@ids)",
                connection
            );
            removal.Parameters.AddWithValue("ids", locations.ToArray());
            await removal.ExecuteNonQueryAsync();
        }
        catch (NpgsqlException)
        {
        }
    }

    private static async Task<RawDataPart> StreamedFromPart(ContentsTable table, Guid location, int part)
    {
        var connection = await OpenWithTable(table);
        try
        {
            return await PipedFromPart(table, connection, location, part);
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    private static async Task<RawDataPart> PipedFromPart(ContentsTable table, NpgsqlConnection connection, Guid location, int part)
    {
        var query = new NpgsqlCommand(
            $"select (select sum(octet_length(data))::bigint from {QualifiedTableName(table)} where id = @id), "
            + $"coalesce((select part_bytes from {UploadsTableName(table)} where id = @id), {WHOLE_PART_BYTES}), data "
            + $"from {QualifiedTableName(table)} where id = @id and part >= @part "
            + $"and not exists (select from {UploadsTableName(table)} where id = @id and not is_complete) order by part",
            connection
        );
        query.Parameters.AddWithValue("id", location);
        query.Parameters.AddWithValue("part", part);
        var rows = await query.ExecuteReaderAsync(CommandBehavior.SequentialAccess);
        if (!await rows.ReadAsync())
        {
            await rows.DisposeAsync();
            throw MissingRawDataException(location);
        }
        var pipe = new Pipe(new PipeOptions(pauseWriterThreshold: 4 * PART_BYTES, resumeWriterThreshold: 2 * PART_BYTES));
        var length = rows.GetInt64(0);
        var uploadPartBytes = rows.GetInt32(1);
        _ = CopyRowsToPipe(connection, rows, pipe.Writer);
        return new RawDataPart(
            length,
            uploadPartBytes,
            pipe.Reader.AsStream()
        );
    }

    private static InvalidOperationException MissingRawDataException(Guid location) =>
        new(
            $"No raw data lies under {location}: a commit has replaced or deleted the blob it belonged to "
            + "since that blob was read. Read the blob again."
        );

    private static string QualifiedTableName(ContentsTable table) => $"{table.Schema()}.apia_contents";

    private static string UploadsTableName(ContentsTable table) => $"{table.Schema()}.apia_uploads";

    private static async Task<NpgsqlConnection> OpenWithTable(ContentsTable table)
    {
        var opened = table.Connection();
        await opened.OpenAsync();
        await Ensure(table, opened);
        return opened;
    }

    private static async Task Ensure(ContentsTable table, NpgsqlConnection connection)
    {
        if (!table.Created.Value)
            await CreateTableOnce(table, connection);
    }

    private static async Task CreateTableOnce(ContentsTable table, NpgsqlConnection connection)
    {
        await table.Creation.WaitAsync();
        try
        {
            if (!table.Created.Value)
                await CreateTableIfMissing(table, connection);
            table.Created.Value = true;
        }
        finally
        {
            table.Creation.Release();
        }
    }

    private static async Task CreateTableIfMissing(ContentsTable table, NpgsqlConnection connection)
    {
        try
        {
            await new NpgsqlCommand(
                $"create schema if not exists {table.Schema()}; "
                + $"create table if not exists {QualifiedTableName(table)} "
                + "(id uuid not null, part integer not null, data bytea not null, primary key (id, part)); "
                + $"create table if not exists {UploadsTableName(table)} "
                + "(id uuid primary key, part_bytes integer not null, is_complete boolean not null)",
                connection
            ).ExecuteNonQueryAsync();
        }
        catch (PostgresException exception) when (IsCreatedByOthers(exception))
        {
        }
    }

    private static bool IsCreatedByOthers(PostgresException exception) =>
        exception.SqlState is PostgresErrorCodes.UniqueViolation
            or PostgresErrorCodes.DuplicateTable
            or PostgresErrorCodes.DuplicateSchema;

    private static async Task Insert(ContentsTable table, NpgsqlConnection connection, Guid location, ArraySegment<byte> data)
    {
        var insertion = new NpgsqlCommand($"insert into {QualifiedTableName(table)} (id, part, data) values (@id, 0, @data)", connection);
        insertion.Parameters.AddWithValue("id", location);
        insertion.Parameters.Add(new NpgsqlParameter<ArraySegment<byte>>("data", NpgsqlDbType.Bytea) { TypedValue = data });
        await insertion.ExecuteNonQueryAsync();
    }

    private static async Task CopyInParts(ContentsTable table, NpgsqlConnection connection, Guid location, Stream raw, byte[] buffer)
    {
        await using var import = await connection.BeginBinaryImportAsync(
            $"copy {QualifiedTableName(table)} (id, part, data) from stdin (format binary)"
        );
        var part = 0;
        var filledBytes = buffer.Length;
        while (filledBytes > 0)
        {
            await import.StartRowAsync();
            await import.WriteAsync(location, NpgsqlDbType.Uuid);
            await import.WriteAsync(part++, NpgsqlDbType.Integer);
            await import.WriteAsync(
                new ArraySegment<byte>(buffer, 0, filledBytes),
                NpgsqlDbType.Bytea
            );
            filledBytes = filledBytes == buffer.Length ? await FilledLength(raw, buffer) : 0;
        }
        await import.CompleteAsync();
    }

    private static async Task<int> FilledLength(Stream raw, byte[] buffer)
    {
        var filledBytes = 0;
        var readBytes = 1;
        while (filledBytes < buffer.Length && readBytes > 0)
        {
            readBytes = await raw.ReadAsync(
                buffer.AsMemory(filledBytes)
            );
            filledBytes += readBytes;
        }
        return filledBytes;
    }

    private static async Task CopyRowsToPipe(NpgsqlConnection connection, NpgsqlDataReader rows, PipeWriter pipe)
    {
        try
        {
            var reading = true;
            do
            {
                var part = await rows.GetFieldValueAsync<byte[]>(2);
                reading = !(await pipe.WriteAsync(part)).IsCompleted;
            } while (reading && await rows.ReadAsync());
            await pipe.CompleteAsync();
        }
        catch (Exception exception)
        {
            await pipe.CompleteAsync(exception);
        }
        finally
        {
            await rows.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    /// <summary>Table with its connections, its schema, and whether it has been created yet.</summary>
    private sealed record ContentsTable(
        Func<NpgsqlConnection> Connection,
        Func<string> Schema,
        SemaphoreSlim Creation,
        StrongBox<bool> Created
    );

    /// <summary>Length of the raw data, the size of the parts it arrived in, and its bytes starting at one part.</summary>
    private sealed record RawDataPart(long Length, int UploadPartBytes, Stream Data);

    /// <summary>Upload whose parts are rows of the contents.</summary>
    // The rows of a part lie under an id of their own until the part has arrived whole.
    private sealed class PostgresUpload(ContentsTable table, Guid location, AwaitedSize size)
        : UploadEnvelope(
            () => Run(
                table,
                location,
                $"insert into {UploadsTableName(table)} (id, part_bytes, is_complete) values (@id, {size.PartBytes}, false)"
            ),
            (part, raw) =>
                WritePart(
                    table,
                    location,
                    Guid.NewGuid(),
                    part * RowsPerPart(size.PartBytes),
                    RowsPerPart(size.PartBytes),
                    raw
                ),
            () =>
                ArrivedParts(
                    table,
                    location,
                    RowsPerPart(size.PartBytes)
                ),
            () => Run(
                table,
                location,
                $"update {UploadsTableName(table)} set is_complete = true where id = @id; "
                + $"insert into {QualifiedTableName(table)} (id, part, data) select @id, 0, '' where {size.Bytes} = 0 "
                + "on conflict do nothing"
            )
        )
    {
        private static async Task Run(ContentsTable table, Guid location, string statement)
        {
            await using var connection = await OpenWithTable(table);
            var change = new NpgsqlCommand(statement, connection);
            change.Parameters.AddWithValue("id", location);
            if (await change.ExecuteNonQueryAsync() == 0)
                throw ClosedUploadException(location);
        }

        private static async Task WritePart(
            ContentsTable table, Guid location, Guid arriving, long firstRow, long rowsPerPart, Stream raw
        )
        {
            var buffer = new byte[PART_BYTES];
            var filledBytes = await FilledLength(raw, buffer);
            await using var connection = await OpenWithTable(table);
            await using var transaction = await connection.BeginTransactionAsync();
            await WriteFilled(
                table,
                connection,
                arriving,
                raw,
                buffer,
                filledBytes
            );
            await VerifyOpen(table, connection, location);
            var move = new NpgsqlCommand(
                $"delete from {QualifiedTableName(table)} where id = @id and part >= @first and part < @first + @rows; "
                + $"update {QualifiedTableName(table)} set id = @id, part = part + @first where id = @arriving",
                connection
            );
            move.Parameters.AddWithValue("id", location);
            move.Parameters.AddWithValue("arriving", arriving);
            move.Parameters.AddWithValue("first", firstRow);
            move.Parameters.AddWithValue("rows", rowsPerPart);
            await move.ExecuteNonQueryAsync();
            await transaction.CommitAsync();
        }

        private static async Task VerifyOpen(ContentsTable table, NpgsqlConnection connection, Guid location)
        {
            var question = new NpgsqlCommand(
                $"select from {UploadsTableName(table)} where id = @id and not is_complete for update",
                connection
            );
            question.Parameters.AddWithValue("id", location);
            await using var rows = await question.ExecuteReaderAsync();
            if (!await rows.ReadAsync())
                throw ClosedUploadException(location);
        }

        private static async IAsyncEnumerable<ArrivedPart> ArrivedParts(ContentsTable table, Guid location, long rowsPerPart)
        {
            await using var connection = await OpenWithTable(table);
            var query = new NpgsqlCommand(
                $"select (part / @rows)::integer, sum(octet_length(data))::bigint from {QualifiedTableName(table)} "
                + "where id = @id and data <> '' group by 1 order by 1",
                connection
            );
            query.Parameters.AddWithValue("id", location);
            query.Parameters.AddWithValue("rows", rowsPerPart);
            await using var rows = await query.ExecuteReaderAsync();
            while (await rows.ReadAsync())
                yield return new ArrivedPart(
                    rows.GetInt32(0),
                    rows.GetInt64(1)
                );
        }

        private static InvalidOperationException ClosedUploadException(Guid location) =>
            new($"The upload to {location} takes no parts: it is complete, or a commit has replaced or aborted it.");
    }
}
