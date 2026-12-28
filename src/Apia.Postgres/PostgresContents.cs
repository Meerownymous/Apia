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

    /// <summary>Contents in a schema, on connections made by the function.</summary>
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

    /// <summary>Contents in the schema of a Marten store made on first use.</summary>
    public PostgresContents(Lazy<IDocumentStore> store)
        : this(
            () => store.Value.Storage.Database.CreateConnection(),
            () => store.Value.Options.DatabaseSchemaName
        )
    {
    }

    /// <summary>Contents in a schema of the database, with their own connection pool.</summary>
    // The pool size counts only if the connection string names none.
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
        // The first part is read before the connection opens, so a slow upload of a small blob uses none meanwhile.
        var filledBytes = await FilledLength(raw, buffer);
        await using var connection = await ConnectionWithTable(table);
        // Raw data of one part needs one insert. Longer raw data goes through one copy statement.
        // Even empty raw data has a first part, so it can be told from raw data that is gone.
        if (filledBytes < PART_BYTES)
            await Insert(
                table,
                connection,
                location,
                new ArraySegment<byte>(buffer, 0, filledBytes)
            );
        else
            await CopyInParts(table, connection, location, raw, buffer);
    }

    private static async Task<Stream> SeekableStream(ContentsTable table, Guid location)
    {
        // The first part comes together with the length, so opening raw data takes one round trip.
        var first = await StreamedFromPart(table, location, 0);
        return new SeekableRawDataStream(
            first.Length,
            first.Data,
            async part => (await StreamedFromPart(table, location, part)).Data
        );
    }

    private static async Task RemoveIgnoringFailure(ContentsTable table, IReadOnlyCollection<Guid> locations)
    {
        try
        {
            await using var connection = await ConnectionWithTable(table);
            var removal = new NpgsqlCommand($"delete from {QualifiedTableName(table)} where id = any(@ids)", connection);
            removal.Parameters.AddWithValue("ids", locations.ToArray());
            await removal.ExecuteNonQueryAsync();
        }
        catch (NpgsqlException)
        {
            // Raw data that is left behind only takes up space, for nothing uses its location any more.
        }
    }

    private static async Task<RawDataPart> StreamedFromPart(ContentsTable table, Guid location, int part)
    {
        var connection = await ConnectionWithTable(table);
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
            $"select (select sum(octet_length(data))::bigint from {QualifiedTableName(table)} where id = @id), data "
            + $"from {QualifiedTableName(table)} where id = @id and part >= @part order by part",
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
        // The columns can only be read in their order, so the length comes before the bytes.
        var length = rows.GetInt64(0);
        _ = PumpRowsIntoPipe(connection, rows, pipe.Writer);
        return new RawDataPart(
            length,
            pipe.Reader.AsStream()
        );
    }

    private static InvalidOperationException MissingRawDataException(Guid location) =>
        new(
            $"No raw data lies under {location}: a commit has replaced or deleted the blob it belonged to "
            + "since that blob was read. Read the blob again."
        );

    private static string QualifiedTableName(ContentsTable table) => $"{table.Schema()}.apia_contents";

    private static async Task<NpgsqlConnection> ConnectionWithTable(ContentsTable table)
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
                + "(id uuid not null, part integer not null, data bytea not null, primary key (id, part))",
                connection
            ).ExecuteNonQueryAsync();
        }
        catch (PostgresException exception) when (
            exception.SqlState is PostgresErrorCodes.UniqueViolation
                or PostgresErrorCodes.DuplicateTable
                or PostgresErrorCodes.DuplicateSchema
        )
        {
            // Another process created it at the same time.
        }
    }

    private static async Task Insert(ContentsTable table, NpgsqlConnection connection, Guid location, ArraySegment<byte> data)
    {
        var insertion = new NpgsqlCommand($"insert into {QualifiedTableName(table)} (id, part, data) values (@id, 0, @data)", connection);
        insertion.Parameters.AddWithValue("id", location);
        insertion.Parameters.Add(new NpgsqlParameter<ArraySegment<byte>>("data", NpgsqlDbType.Bytea) { TypedValue = data });
        await insertion.ExecuteNonQueryAsync();
    }

    private static async Task CopyInParts(ContentsTable table, NpgsqlConnection connection, Guid location, Stream raw, byte[] buffer)
    {
        // The buffer already has the full first part.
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

    private static async Task PumpRowsIntoPipe(NpgsqlConnection connection, NpgsqlDataReader rows, PipeWriter pipe)
    {
        try
        {
            var reading = true;
            do
            {
                var part = await rows.GetFieldValueAsync<byte[]>(1);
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

    /// <summary>Table with its connections, its schema, and whether it is created already.</summary>
    private sealed record ContentsTable(
        Func<NpgsqlConnection> Connection,
        Func<string> Schema,
        SemaphoreSlim Creation,
        StrongBox<bool> Created
    );

    /// <summary>Length of the raw data, and its bytes from one part on.</summary>
    private sealed record RawDataPart(long Length, Stream Data);

    /// <summary>Raw data as a stream that can seek.</summary>
    // A seek opens the part at that place and skips the bytes before it.
    private sealed class SeekableRawDataStream(long length, Stream first, Func<int, Task<Stream>> partAsStream) : Stream
    {
        private long position;
        private long readerPosition;
        private Stream reader = first;

        public override bool CanRead => true;

        public override bool CanSeek => true;

        public override bool CanWrite => false;

        public override long Length => length;

        public override long Position
        {
            get => position;
            set => position = value;
        }

        public override void Flush()
        {
        }

        public override long Seek(long offset, SeekOrigin origin)
        {
            position = origin switch
            {
                SeekOrigin.Begin => offset,
                SeekOrigin.Current => position + offset,
                _ => length + offset
            };
            return position;
        }

        public override int Read(byte[] buffer, int offset, int count) =>
            ReadAsync(
                buffer.AsMemory(offset, count)
            ).AsTask()
                .GetAwaiter()
                .GetResult();

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellation = default)
        {
            var readBytes = 0;
            if (position < length)
            {
                await MoveReaderToPosition(cancellation);
                readBytes = await reader.ReadAsync(buffer, cancellation);
                position += readBytes;
                readerPosition += readBytes;
            }
            return readBytes;
        }

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                reader.Dispose();
            base.Dispose(disposing);
        }

        private async Task MoveReaderToPosition(CancellationToken cancellation)
        {
            if (readerPosition != position)
            {
                await reader.DisposeAsync();
                var part = (int)(position / PART_BYTES);
                reader = await partAsStream(part);
                readerPosition = (long)part * PART_BYTES;
                await reader.ReadExactlyAsync(new byte[position - readerPosition], cancellation);
                readerPosition = position;
            }
        }
    }
}
