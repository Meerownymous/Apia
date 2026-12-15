using System.Data;
using System.IO.Pipelines;
using Apia.Memory.Blobs;
using Marten;
using Npgsql;
using NpgsqlTypes;

namespace Apia.Postgres;

/// <summary>
/// Contents in a table of the given schema, reached through the connections the given function opens, one row per
/// bounded part. Raw data is copied in with one statement and streamed back part by part, so no more than a few parts
/// are held in process at once. A stream states its length and seeks to any offset by reading again from the part it
/// lies in; it holds a connection from its first read until it is read to its end, sought or disposed.
/// </summary>
public sealed class PostgresContents(Func<NpgsqlConnection> connection, Func<string> schema) : IContents
{
    private const int PART_BYTES = 64 * 1024;
    private readonly SemaphoreSlim creation = new(1, 1);
    private bool created;

    /// <summary>The contents in the schema of the Marten store, through its connections.</summary>
    public PostgresContents(IDocumentStore store)
        : this(
            () => store.Storage.Database.CreateConnection(),
            () => store.Options.DatabaseSchemaName
        )
    {
    }

    /// <summary>The contents in the given schema of the database at the connection string, through a pool of their own.</summary>
    public PostgresContents(string connection, string schema)
        : this(
            new Lazy<NpgsqlDataSource>(() => NpgsqlDataSource.Create(connection)),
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

    public async Task Write(Guid location, Stream raw)
    {
        var buffer = new byte[PART_BYTES];
        // The first part is read ahead of the connection, so a slow upload of a small blob holds none.
        var filledBytes = await Filled(raw, buffer);
        await using var connection = await Opened();
        // Raw data of one part takes one insert; longer raw data streams through one copy statement.
        // Every raw data holds a first part, so empty raw data reads back apart from raw data that is gone.
        if (filledBytes < PART_BYTES)
            await Insert(
                connection,
                location,
                new ArraySegment<byte>(buffer, 0, filledBytes)
            );
        else
            await Copy(connection, location, raw, buffer);
    }

    public async Task<Stream> Stream(Guid location)
    {
        // The first part comes with the length, so opening raw data takes one round trip.
        var first = await Streamed(location, 0);
        return new SeekableRawDataStream(
            first.Length,
            first.Data,
            async part => (await Streamed(location, part)).Data
        );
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
            // Raw data that stays behind lies under a location that is given up, and takes up space alone.
        }
    }

    /// <summary>The raw data under the location from the given part on, as a stream that owns its connection.</summary>
    private async Task<RawDataPart> Streamed(Guid location, int part)
    {
        var connection = await Opened();
        try
        {
            return await Pumped(connection, location, part);
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    /// <summary>The raw data from the given part on, pumped through a pipe by the rows that read it.</summary>
    private async Task<RawDataPart> Pumped(NpgsqlConnection connection, Guid location, int part)
    {
        var query = new NpgsqlCommand(
            $"select (select sum(octet_length(data))::bigint from {Table()} where id = @id), data "
            + $"from {Table()} where id = @id and part >= @part order by part",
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
        // Read in the order of its columns, the length ahead of the bytes.
        var length = rows.GetInt64(0);
        _ = Pump(connection, rows, pipe.Writer);
        return new RawDataPart(
            length,
            pipe.Reader.AsStream()
        );
    }

    /// <summary>The refusal that no raw data lies under the location.</summary>
    private static InvalidOperationException MissingRawData(Guid location) =>
        new(
            $"No raw data lies under {location}: a commit has replaced or deleted the blob it belonged to "
            + "since that blob was read. Read the blob again."
        );

    /// <summary>The table of the raw data, in the given schema.</summary>
    private string Table() => $"{schema()}.apia_contents";

    /// <summary>An open connection, the table created first where it is missing.</summary>
    private async Task<NpgsqlConnection> Opened()
    {
        var opened = connection();
        await opened.OpenAsync();
        await Ensure(opened);
        return opened;
    }

    private async Task Ensure(NpgsqlConnection connection)
    {
        if (!created)
            await Settle(connection);
    }

    /// <summary>Creates the table once, while no other caller creates it.</summary>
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

    /// <summary>Creates the schema and the table, letting the same creation from elsewhere stand.</summary>
    private async Task Create(NpgsqlConnection connection)
    {
        try
        {
            await new NpgsqlCommand(
                $"create schema if not exists {schema()}; "
                + $"create table if not exists {Table()} "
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
    /// Copies the raw data in part by part with one statement and without a transaction, the buffer holding its full
    /// first part.
    /// </summary>
    private async Task Copy(NpgsqlConnection connection, Guid location, Stream raw, byte[] buffer)
    {
        await using var import = await connection.BeginBinaryImportAsync(
            $"copy {Table()} (id, part, data) from stdin (format binary)"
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

    /// <summary>How many bytes of the raw data fill the buffer, fewer only where the raw data ends.</summary>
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

    /// <summary>Hands the rows' parts to the pipe one by one, ending where its reader stops reading.</summary>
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

    /// <summary>The length of raw data, and its bytes from one part on.</summary>
    private sealed record RawDataPart(long Length, Stream Data);

    /// <summary>
    /// Raw data of the given length, read from its first byte on through the given stream, and from the parts that
    /// the given function opens. A seek to another offset opens the part that offset lies in and passes over the bytes
    /// before it.
    /// </summary>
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

        /// <summary>The reader, opened at the part of the position and read up to the position, where it lies elsewhere.</summary>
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
