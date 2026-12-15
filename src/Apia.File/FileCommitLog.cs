using System.Buffers.Text;
using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text;
using OneOf;
using Apia;

namespace Apia.File;

/// <summary>
/// The commit log of one directory, kept in <c>.apia.&lt;generation&gt;.log</c>: a head, and a frame for each commit.
/// </summary>
public sealed class FileCommitLog(string directory) : ICommitLog
{
    // A head names the sequence the log starts at. A frame names its sequence and length, the changed entities with their
    // bytes and the steps they leave waiting, and ends in a checksum. A frame cut short ends the log.
    // The digits of the widest long.
    private const int LONG_DIGITS = 19;
    // The head of a log: the sequence it starts at and a newline.
    private const int HEAD_BYTES = LONG_DIGITS + 1;
    // The sequence in the head of a frame, behind an F and a space.
    private const int FRAME_SEQUENCE_START = 2;
    // The length of the changes in the head of a frame, behind the sequence and a space.
    private const int FRAME_LENGTH_START = FRAME_SEQUENCE_START + LONG_DIGITS + 1;
    // The head of a frame, up to the newline behind the length of its changes.
    private const int FRAME_HEAD_BYTES = FRAME_LENGTH_START + LONG_DIGITS + 1;
    // The half of a SHA-256 that a frame carries of its head and changes, spelled in two digits for each byte.
    private const int CHECKSUM_BYTES = 16;
    private const int CHECKSUM_DIGITS = 2 * CHECKSUM_BYTES;
    // The tail of a frame: its checksum and a newline.
    private const int FRAME_TAIL_BYTES = CHECKSUM_DIGITS + 1;

    private readonly SemaphoreSlim gate = new(1, 1);
    private OneOf<LogState, None> latest = new None(typeof(LogState));

    public async Task<LogState> State()
    {
        await gate.WaitAsync();
        try
        {
            var knownState = Current(
                latest.Match(state => state, _ => Empty(Newest()))
            );
            var file = new FileInfo(knownState.Log);
            var length = file.Exists ? file.Length : 0;
            var readState = length > knownState.Length ? await ReadOn(knownState, length) : knownState;
            latest = readState;
            return readState;
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task Append(
        LogState basis,
        IReadOnlyCollection<OneOf<EntitySave, EntityRemoval>> changes,
        IReadOnlyCollection<string> waitingSteps
    )
    {
        Directory.CreateDirectory(directory);
        var frame = Frame(basis.Sequence + 1, changes, waitingSteps);
        await using var log = new FileStream(basis.Log, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.ReadWrite | FileShare.Delete);
        try
        {
            log.SetLength(basis.Length);
            if (basis.Length == 0)
                await log.WriteAsync(
                    Encoding.ASCII.GetBytes($"{basis.Sequence:D19}\n")
                );
            log.Seek(
                Math.Max(basis.Length, HEAD_BYTES),
                SeekOrigin.Begin
            );
            await log.WriteAsync(frame);
        }
        catch
        {
            // A frame that may not stand whole in the log leaves it as the given state has it.
            log.SetLength(basis.Length);
            throw;
        }
    }

    public async Task Flush()
    {
        var newestLog = (await State()).Log;
        // A log that a merge has taken away stands flushed in the files it was merged into.
        if (System.IO.File.Exists(newestLog))
            Flushed(newestLog);
    }

    public async Task<PendingMove> Successor(LogState basis, long sequence)
    {
        Directory.CreateDirectory(directory);
        var pendingPath = Path.Combine(directory, $".apia.{Guid.NewGuid():N}.pending");
        try
        {
            await using (var log = new FileStream(pendingPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                await log.WriteAsync(
                    Encoding.ASCII.GetBytes($"{sequence:D19}\n")
                );
                log.Flush(flushToDisk: true);
            }
            return new PendingMove(
                pendingPath,
                Log(basis.Generation + 1)
            );
        }
        catch
        {
            System.IO.File.Delete(pendingPath);
            throw;
        }
    }

    /// <summary>The log at this path, every byte of it on the disk.</summary>
    private static void Flushed(string path)
    {
        try
        {
            using var log = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite | FileShare.Delete);
            log.Flush(flushToDisk: true);
        }
        catch (FileNotFoundException)
        {
            // Merged away since it was looked up.
        }
    }

    /// <summary>The log of this generation.</summary>
    private string Log(long generation) => Path.Combine(directory, $".apia.{generation}.log");

    /// <summary>The newest generation of a log in the directory, the first where there is none.</summary>
    private long Newest() =>
        Directory.Exists(directory)
            ? Directory.EnumerateFiles(directory, ".apia.*.log")
                .Select(log => Path.GetFileName(log)[".apia.".Length..^".log".Length])
                .Select(generation => long.TryParse(generation, out var number) ? number : 0)
                .DefaultIfEmpty(0)
                .Max()
            : 0;

    /// <summary>The known state while its log is the newest, else the empty state of the newest log.</summary>
    private LogState Current(LogState knownState)
    {
        var generation = knownState.Generation;
        // Older logs go oldest first, so a log that is gone leaves the newest to be looked up among the files.
        // The successor is asked for first: a log still standing after its successor was found missing had none.
        while (System.IO.File.Exists(
            Log(generation + 1)
        ))
            generation++;
        if (!System.IO.File.Exists(
            Log(generation)
        ))
            generation = Newest();
        return generation == knownState.Generation ? knownState : Empty(generation);
    }

    /// <summary>The state of a log of this generation that holds nothing.</summary>
    private LogState Empty(long generation) =>
        new(
            Log(generation),
            generation,
            0,
            0,
            0,
            ImmutableDictionary<string, EntityLog>.Empty,
            ImmutableList<string>.Empty
        );

    /// <summary>The state with every whole frame added that the log holds behind it, up to this length.</summary>
    private async Task<LogState> ReadOn(LogState knownState, long length)
    {
        var bytes = new byte[length - knownState.Length];
        await using (var log = new FileStream(knownState.Log, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
        {
            log.Seek(knownState.Length, SeekOrigin.Begin);
            await log.ReadExactlyAsync(bytes);
        }
        return knownState.Length == 0
            ? Headed(knownState, bytes)
            : Framed(knownState, bytes, knownState.Length);
    }

    /// <summary>The state of a log read from its first byte: its head, where it is whole, and its frames.</summary>
    private static LogState Headed(LogState knownState, byte[] bytes) =>
        bytes.Length >= HEAD_BYTES
            ? Number(
                bytes.AsSpan(0, LONG_DIGITS)
            ).Match(
                sequence =>
                    Framed(
                        knownState with { Sequence = sequence, Length = HEAD_BYTES },
                        bytes.AsSpan(HEAD_BYTES)
                            .ToArray(),
                        HEAD_BYTES
                    ),
                _ => knownState
            )
            : knownState;

    /// <summary>
    /// The state with the frames among these bytes added, up to the first one whose checksum fails.
    /// </summary>
    private static LogState Framed(LogState knownState, byte[] bytes, long offset) =>
        // Several frames can stand unflushed at once, so a crash can cut any of them; the first one cut ends the log.
        Frames(bytes)
            .TakeWhile(frame => Holds(bytes, frame))
            .Aggregate(knownState, (state, frame) => Added(state, bytes, frame, offset));

    /// <summary>Every frame these bytes hold whole, front to back.</summary>
    private static IReadOnlyList<FrameSpan> Frames(byte[] bytes)
    {
        var frames = new List<FrameSpan>();
        var at = 0L;
        var reading = true;
        while (reading)
            reading = Whole(bytes, at)
                .Match(
                    frame =>
                    {
                        frames.Add(frame);
                        at += FRAME_HEAD_BYTES + frame.BodyLength + FRAME_TAIL_BYTES;
                        return true;
                    },
                    _ => false
                );
        return frames;
    }

    /// <summary>
    /// The frame starting at this offset of the bytes where they hold it whole, or <see cref="None"/>.
    /// </summary>
    private static OneOf<FrameSpan, None> Whole(byte[] bytes, long at) =>
        bytes.Length - at >= FRAME_HEAD_BYTES
            ? Opened(
                bytes.AsSpan((int)at, FRAME_HEAD_BYTES),
                at
            ).Match(
                frame => bytes.Length - at >= FRAME_HEAD_BYTES + frame.BodyLength + FRAME_TAIL_BYTES
                    ? OneOf<FrameSpan, None>.FromT0(frame)
                    : new None(typeof(FrameSpan)),
                none => none
            )
            : new None(typeof(FrameSpan));

    /// <summary>The frame a head spells at this offset, or <see cref="None"/> where the bytes spell no head.</summary>
    private static OneOf<FrameSpan, None> Opened(ReadOnlySpan<byte> head, long at) =>
        head[0] == (byte)'F' && head[1] == (byte)' ' && head[FRAME_LENGTH_START - 1] == (byte)' ' && head[^1] == (byte)'\n'
            ? Spelled(
                Number(
                    head.Slice(FRAME_SEQUENCE_START, LONG_DIGITS)
                ),
                Number(
                    head.Slice(FRAME_LENGTH_START, LONG_DIGITS)
                ),
                at
            )
            : new None(typeof(FrameSpan));

    /// <summary>
    /// The frame of these numbers, or <see cref="None"/> where one spells no number or the length is too great.
    /// </summary>
    private static OneOf<FrameSpan, None> Spelled(OneOf<long, None> sequence, OneOf<long, None> length, long at) =>
        sequence.Match(
            sequence =>
                length.Match(
                    bytes =>
                        bytes <= int.MaxValue
                            ? OneOf<FrameSpan, None>.FromT0(
                                new FrameSpan(at, sequence, (int)bytes)
                            )
                            : new None(typeof(FrameSpan)),
                    none => none
                ),
            none => none
        );

    /// <summary>Whether the checksum at the tail of this frame matches its head and changes.</summary>
    private static bool Holds(byte[] bytes, FrameSpan frame) =>
        Checksum(
            bytes.AsSpan((int)frame.Start, FRAME_HEAD_BYTES + frame.BodyLength)
        ).AsSpan()
            .SequenceEqual(
                bytes.AsSpan((int)frame.Start + FRAME_HEAD_BYTES + frame.BodyLength, CHECKSUM_DIGITS)
            );

    /// <summary>The first half of the SHA-256 of these bytes, in upper-case hexadecimal ASCII.</summary>
    private static byte[] Checksum(ReadOnlySpan<byte> bytes) =>
        Encoding.ASCII.GetBytes(
            Convert.ToHexString(
                SHA256.HashData(bytes)
                    .AsSpan(0, CHECKSUM_BYTES)
            )
        );

    /// <summary>The state with one frame's changes and waiting steps added.</summary>
    private static LogState Added(LogState state, byte[] bytes, FrameSpan frame, long offset)
    {
        var logs = state.EntityLogs.ToBuilder();
        var waitingSteps = state.WaitingSteps.ToBuilder();
        var changes = state.ChangeCount;
        var at = (int)frame.Start + FRAME_HEAD_BYTES;
        var end = at + frame.BodyLength;
        while (at < end)
        {
            var newline = Array.IndexOf(bytes, (byte)'\n', at, end - at);
            var line = Encoding.UTF8.GetString(bytes, at, newline - at);
            var fields = line.Split('\t');
            at = newline + 1;
            switch (fields)
            {
                case ["S", var folder, var name, var id, var version, var length]:
                    logs[Path.Combine(folder, name)] = Changed(
                        logs,
                        folder,
                        name,
                        frame.Sequence,
                        Guid.ParseExact(id, "N"),
                            new StoredPlace(
                                state.Log,
                                Guid.ParseExact(version, "N"),
                                offset + at,
                                int.Parse(length)
                            )
                    );
                    at += int.Parse(length) + 1;
                    changes++;
                    break;
                case ["R", var folder, var name, var id]:
                    logs[Path.Combine(folder, name)] = Changed(
                        logs,
                        folder,
                        name,
                        frame.Sequence,
                        Guid.ParseExact(id, "N"),
                        new None(typeof(StoredPlace))
                    );
                    changes++;
                    break;
                default:
                    waitingSteps.Add(line);
                    break;
            }
        }
        return state with
        {
            Sequence = frame.Sequence,
            Length = offset + frame.Start + FRAME_HEAD_BYTES + frame.BodyLength + FRAME_TAIL_BYTES,
            ChangeCount = changes,
            EntityLogs = logs.ToImmutable(),
            WaitingSteps = waitingSteps.ToImmutable()
        };
    }

    /// <summary>What the log holds under one name once this commit changed one of its ids.</summary>
    private static EntityLog Changed(
        IDictionary<string, EntityLog> logs,
        string folder,
        string name,
        long sequence,
        Guid id,
        OneOf<StoredPlace, None> entry
    ) =>
        logs.TryGetValue(
            Path.Combine(folder, name),
            out var knownLog
        )
            ? knownLog with { Sequence = sequence, Entries = knownLog.Entries.SetItem(id, entry) }
            : new EntityLog(
                folder,
                name,
                sequence,
                ImmutableDictionary<Guid, OneOf<StoredPlace, None>>.Empty.Add(id, entry)
            );

    /// <summary>The bytes of one frame: its head, its changes and waiting steps, and its checksum.</summary>
    private static byte[] Frame(
        long sequence,
        IReadOnlyCollection<OneOf<EntitySave, EntityRemoval>> changes,
        IReadOnlyCollection<string> waitingSteps
    )
    {
        using var body = new MemoryStream();
        foreach (var change in changes)
            change.Switch(
                saved =>
                {
                    body.Write(
                        Encoding.UTF8.GetBytes($"S\t{saved.Directory}\t{saved.Name}\t{saved.Id:N}\t{saved.Version:N}\t{saved.Body.Length}\n")
                    );
                    body.Write(saved.Body);
                    body.WriteByte((byte)'\n');
                },
                removed =>
                    body.Write(
                        Encoding.UTF8.GetBytes($"R\t{removed.Directory}\t{removed.Name}\t{removed.Id:N}\n")
                    )
            );
        foreach (var line in waitingSteps)
            body.Write(
                Encoding.UTF8.GetBytes($"{line}\n")
            );
        using var frame = new MemoryStream();
        frame.Write(
            Encoding.ASCII.GetBytes($"F {sequence:D19} {body.Length:D19}\n")
        );
        body.WriteTo(frame);
        frame.Write(
            Checksum(
                frame.GetBuffer()
                    .AsSpan(0, (int)frame.Length)
            )
        );
        frame.WriteByte((byte)'\n');
        return frame.ToArray();
    }

    /// <summary>The number these decimal digits spell, or <see cref="None"/> where they spell none.</summary>
    private static OneOf<long, None> Number(ReadOnlySpan<byte> digits) =>
        Utf8Parser.TryParse(digits, out long number, out var digitCount) && digitCount == digits.Length
            ? number
            : new None(typeof(long));

    /// <summary>A frame within bytes read from the log.</summary>
    private sealed record FrameSpan(long Start, long Sequence, int BodyLength);
}
