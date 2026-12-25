using System.Data;
using System.IO.Pipelines;
using System.Runtime.CompilerServices;
using Apia.Memory.Blobs;
using Marten;
using Npgsql;
using NpgsqlTypes;

namespace Apia.Postgres;

/// <summary>Contents that keep raw data in a table of Postgres, divided into parts of limited size.</summary>
// An open stream uses one connection until it is closed.
public sealed class PostgresContents : ContentsEnvelope
{
    private const int PART_BYTES = 64 * 1024;
    private const int DEFAULT_POOL_SIZE = 20;

    /// <summary>The contents in a schema, with a function that gives the connections.</summary>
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

    /// <summary>The contents in the schema of the given Marten store.</summary>
    public PostgresContents(IDocumentStore store)
        : this(
            new Lazy<IDocumentStore>(() => store)
        )
    {
    }

    /// <summary>The contents in the schema of a Marten store that is made on first use.</summary>
    public PostgresContents(Lazy<IDocumentStore> store)
        : this(
            () => store.Value.Storage.Database.CreateConnection(),
            () => store.Value.Options.DatabaseSchemaName
        )
    {
    }

    /// <summary>The contents in a schema of the database, with their own connection pool.</summary>
    // The pool size counts only if the connection string names none.
    public PostgresContents(string connection, string schema, int poolSize = DEFAULT_POOL_SIZE)
        : this(
            new Lazy<NpgsqlDataSource>(() =>
                NpgsqlDataSource.Create(
                    Pooled(connection, poolSize)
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
            (location, raw) => Write(table, location, raw),
            location => SeekableStream(table, location),
            locations => locations.Count == 0 ? Task.CompletedTask : Remove(table, locations)
        )
    {
    }

    /// <summary>The connection string with this pool size, unless it already names one.</summary>
    private static string Pooled(string connection, int poolSize)
    {
        var settings = new NpgsqlConnectionStringBuilder(connection);
        if (!settings.ShouldSerialize("Maximum Pool Size"))
            settings.MaxPoolSize = Math.Max(poolSize, settings.MinPoolSize);
        return settings.ConnectionString;
    }

    /// <summary>Writes the raw data under this location, part by part.</summary>
    private static async Task Write(ContentsTable table, Guid location, Stream raw)
    {
        var buffer = new byte[PART_BYTES];
        // The first part is read before the connection opens, so a slow upload of a small blob uses none meanwhile.
        var filledBytes = await Filled(raw, buffer);
        await using var connection = await Opened(table);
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
            await Copy(table, connection, location, raw, buffer);
    }

    /// <summary>The raw data at this location, as a stream that can seek.</summary>
    private static async Task<Stream> SeekableStream(ContentsTable table, Guid location)
    {
        // The first part comes together with the length, so opening raw data takes one round trip.
        var first = await Streamed(table, location, 0);
        return new SeekableRawDataStream(
            first.Length,
            first.Data,
            async part => (await Streamed(table, location, part)).Data
        );
    }

    /// <summary>Removes the raw data under these locations, and ignores a failure of the database.</summary>
    private static async Task Remove(ContentsTable table, IReadOnlyCollection<Guid> locations)
    {
        try
        {
            await using var connection = await Opened(table);
            var removal = new NpgsqlCommand($"delete from {Table(table)} where id = any(@ids)", connection);
            removal.Parameters.AddWithValue("ids", locations.ToArray());
            await removal.ExecuteNonQueryAsync();
        }
        catch (NpgsqlException)
        {
            // Raw data that is left behind only takes up space, for nothing uses its location any more.
        }
    }

    /// <summary>
    /// The raw data at this location from one part on, as a stream that closes its connection at the end.
    /// </summary>
    private static async Task<RawDataPart> Streamed(ContentsTable table, Guid location, int part)
    {
        var connection = await Opened(table);
        try
        {
            return await Pumped(table, connection, location, part);
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    /// <summary>The raw data from one part on, passed through a pipe while its rows are read.</summary>
    private static async Task<RawDataPart> Pumped(ContentsTable table, NpgsqlConnection connection, Guid location, int part)
    {
        var query = new NpgsqlCommand(
            $"select (select sum(octet_length(data))::bigint from {Table(table)} where id = @id), data "
            + $"from {Table(table)} where id = @id and part >= @part order by part",
            connection
        );
        query.Parameters.AddWithValue("id", location);
        query.Parameters.AddWithValue("part", part);
        var rows = await query.ExecuteReaderAsync(CommandBehavior.SequentialAccess);
        if (!await rows.ReadAsync())
        {
            await rows.DisposeAsync();
            throw MissingRawData(location);
        }
        var pipe = new Pipe(
            new PipeOptions(pauseWriterThreshold: 4 * PART_BYTES, resumeWriterThreshold: 2 * PART_BYTES)
        );
        // The columns can only be read in their order, so the length comes before the bytes.
        var length = rows.GetInt64(0);
        _ = Pump(connection, rows, pipe.Writer);
        return new RawDataPart(
            length,
            pipe.Reader.AsStream()
        );
    }

    /// <summary>The exception for raw data that is no longer there.</summary>
    private static InvalidOperationException MissingRawData(Guid location) =>
        new(
            $"No raw data lies under {location}: a commit has replaced or deleted the blob it belonged to "
            + "since that blob was read. Read the blob again."
        );

    /// <summary>The name of the table with the raw data, in its schema.</summary>
    private static string Table(ContentsTable table) => $"{table.Schema()}.apia_contents";

    /// <summary>An open connection to a database that has the table.</summary>
    private static async Task<NpgsqlConnection> Opened(ContentsTable table)
    {
        var opened = table.Connection();
        await opened.OpenAsync();
        await Ensure(table, opened);
        return opened;
    }

    private static async Task Ensure(ContentsTable table, NpgsqlConnection connection)
    {
        if (!table.Created.Value)
            await Settle(table, connection);
    }

    /// <summary>Creates the table once, while other callers wait.</summary>
    private static async Task Settle(ContentsTable table, NpgsqlConnection connection)
    {
        await table.Creation.WaitAsync();
        try
        {
            if (!table.Created.Value)
                await Create(table, connection);
            table.Created.Value = true;
        }
        finally
        {
            table.Creation.Release();
        }
    }

    /// <summary>
    /// Creates the schema and the table, and ignores that another process created them at the same time.
    /// </summary>
    private static async Task Create(ContentsTable table, NpgsqlConnection connection)
    {
        try
        {
            await new NpgsqlCommand(
                $"create schema if not exists {table.Schema()}; "
                + $"create table if not exists {Table(table)} "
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
        }
    }

    private static async Task Insert(ContentsTable table, NpgsqlConnection connection, Guid location, ArraySegment<byte> data)
    {
        var insertion = new NpgsqlCommand($"insert into {Table(table)} (id, part, data) values (@id, 0, @data)", connection);
        insertion.Parameters.AddWithValue("id", location);
        insertion.Parameters.Add(
            new NpgsqlParameter<ArraySegment<byte>>("data", NpgsqlDbType.Bytea) { TypedValue = data }
        );
        await insertion.ExecuteNonQueryAsync();
    }

    /// <summary>Copies the raw data into the table, part by part, with one statement and no transaction.</summary>
    // The buffer already has the first part, which is full.
    private static async Task Copy(ContentsTable table, NpgsqlConnection connection, Guid location, Stream raw, byte[] buffer)
    {
        await using var import = await connection.BeginBinaryImportAsync(
            $"copy {Table(table)} (id, part, data) from stdin (format binary)"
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
            filledBytes = filledBytes == buffer.Length ? await Filled(raw, buffer) : 0;
        }
        await import.CompleteAsync();
    }

    /// <summary>How many bytes of raw data were read into the buffer, fewer than its size only at the end.</summary>
    private static async Task<int> Filled(Stream raw, byte[] buffer)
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

    /// <summary>Passes the parts from the rows to the pipe, until its reader stops reading.</summary>
    private static async Task Pump(NpgsqlConnection connection, NpgsqlDataReader rows, PipeWriter pipe)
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

    /// <summary>The table of the contents: its connections, its schema, and whether it is created already.</summary>
    private sealed record ContentsTable(
        Func<NpgsqlConnection> Connection,
        Func<string> Schema,
        SemaphoreSlim Creation,
        StrongBox<bool> Created
    );

    /// <summary>The length of the raw data, and its bytes from one part on.</summary>
    private sealed record RawDataPart(long Length, Stream Data);

    /// <summary>Raw data as a stream that can seek.</summary>
    // After a seek it opens the part at that place and skips the bytes before it.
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
                await Aligned(cancellation);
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

        /// <summary>Moves the reader to the position, if it is somewhere else.</summary>
        private async Task Aligned(CancellationToken cancellation)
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
