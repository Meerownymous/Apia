using System.Buffers.Text;
using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using OneOf;
using Apia;

namespace Apia.File;

/// <summary>
/// The commit log of one directory, kept in <c>.apia.&lt;generation&gt;.log</c>; a log of an earlier version throws
/// InvalidOperationException.
/// </summary>
public sealed class FileCommitLog : CommitLogEnvelope
{
    // A head names the sequence the log starts at. A frame names its sequence and length, the changed entities with their
    // bytes and the steps they leave waiting, and ends in a checksum. A frame cut short ends the log.
    // The bytes of an entity are erased once a later frame replaces them. So the checksum of a frame takes them as
    // blank, and each entity has a checksum of its own.
    private const char FRAME_LETTER = 'H';
    // The letters that began the frames of earlier versions, which named an entity without its namespace.
    private const string EARLIER_FRAME_LETTERS = "FG";
    // The digits of the widest long.
    private const int LONG_DIGITS = 19;
    // The head of a log: the sequence it starts at and a newline.
    private const int HEAD_BYTES = LONG_DIGITS + 1;
    // The sequence in the head of a frame, behind its letter and a space.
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

    /// <summary>The commit log of the given directory, with nothing known of it.</summary>
    public FileCommitLog(string directory)
        : this(
            directory,
            new KnownLog(
                new SemaphoreSlim(1, 1),
                new StrongBox<OneOf<LogState, None>>(
                    new None(typeof(LogState))
                ),
                new StrongBox<(string, long)>((string.Empty, 0))
            )
        )
    {
    }

    private FileCommitLog(string directory, KnownLog known)
        : base(
            () => State(directory, known),
            (basis, changes, waitingSteps) => Append(directory, known, basis, changes, waitingSteps),
            () => Flush(directory, known),
            (basis, sequence) => Successor(directory, basis, sequence)
        )
    {
    }

    private static async Task<LogState> State(string directory, KnownLog known)
    {
        await known.Gate.WaitAsync();
        try
        {
            var knownState = Current(
                directory,
                known.Latest.Value.Match(
                    state => state,
                    _ =>
                        Empty(
                            directory,
                            Newest(directory)
                        )
                )
            );
            var file = new FileInfo(knownState.Log);
            var length = file.Exists ? file.Length : 0;
            var readState = length > knownState.Length ? await ReadOn(knownState, length) : knownState;
            known.Latest.Value = readState;
            return readState;
        }
        finally
        {
            known.Gate.Release();
        }
    }

    private static async Task Append(
        string directory,
        KnownLog known,
        LogState basis,
        IReadOnlyCollection<OneOf<EntitySave, EntityRemoval>> changes,
        IReadOnlyCollection<string> waitingSteps
    )
    {
        var frame = Frame(basis.Sequence + 1, changes, waitingSteps);
        Write(directory, basis, frame);
        // The state names bytes of the log, so it is known once they all stand there.
        await Remember(
            known,
            Added(
                basis,
                Read(
                    frame,
                    new FrameSpan(0, basis.Sequence + 1, frame.Length - FRAME_HEAD_BYTES - FRAME_TAIL_BYTES),
                    basis.Log,
                    Math.Max(basis.Length, HEAD_BYTES)
                )
            )
        );
    }

    private static async Task Flush(string directory, KnownLog known)
    {
        var state = await State(directory, known);
        // The head of a log stands on the disk from the merge that wrote it.
        if (state.Length <= HEAD_BYTES || (state.Log, state.Length) == known.FlushedPart.Value)
            return;
        Flushed(state.Log);
        known.FlushedPart.Value = (state.Log, state.Length);
    }

    private static async Task<PendingMove> Successor(string directory, LogState basis, long sequence)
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
                Log(directory, basis.Generation + 1)
            );
        }
        catch
        {
            System.IO.File.Delete(pendingPath);
            throw;
        }
    }

    /// <summary>Writes this frame behind the given state, a new log's head ahead of it.</summary>
    private static void Write(string directory, LogState basis, byte[] frame)
    {
        Directory.CreateDirectory(directory);
        using var log = System.IO.File.OpenHandle(
            basis.Log,
            FileMode.OpenOrCreate,
            FileAccess.ReadWrite,
            FileShare.ReadWrite | FileShare.Delete
        );
        try
        {
            // What lies behind the state is a frame that a crash has cut.
            if (RandomAccess.GetLength(log) > basis.Length)
                RandomAccess.SetLength(log, basis.Length);
            RandomAccess.Write(
                log,
                basis.Length == 0
                    ? [
                        .. Encoding.ASCII.GetBytes($"{basis.Sequence:D19}\n"),
                        .. frame
                    ]
                    : frame,
                basis.Length
            );
        }
        catch
        {
            // A frame that may not stand whole in the log leaves it as the given state has it.
            RandomAccess.SetLength(log, basis.Length);
            throw;
        }
    }

    /// <summary>Keeps this state as the latest one.</summary>
    private static async Task Remember(KnownLog known, LogState state)
    {
        await known.Gate.WaitAsync();
        known.Latest.Value = state;
        known.Gate.Release();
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
    private static string Log(string directory, long generation) => Path.Combine(directory, $".apia.{generation}.log");

    /// <summary>The newest generation of a log in the directory, the first where there is none.</summary>
    private static long Newest(string directory) =>
        Directory.Exists(directory)
            ? Directory.EnumerateFiles(directory, ".apia.*.log")
                .Select(log => Path.GetFileName(log)[".apia.".Length..^".log".Length])
                .Select(generation => long.TryParse(generation, out var number) ? number : 0)
                .DefaultIfEmpty(0)
                .Max()
            : 0;

    /// <summary>The known state while its log is the newest, else the empty state of the newest log.</summary>
    private static LogState Current(string directory, LogState knownState)
    {
        var generation = knownState.Generation;
        // Older logs go oldest first, so a log that is gone leaves the newest to be looked up among the files.
        // The successor is asked for first: a log still standing after its successor was found missing had none.
        while (System.IO.File.Exists(
            Log(directory, generation + 1)
        ))
            generation++;
        if (!System.IO.File.Exists(
            Log(directory, generation)
        ))
            generation = Newest(directory);
        return generation == knownState.Generation ? knownState : Empty(directory, generation);
    }

    /// <summary>The state of a log of this generation that holds nothing.</summary>
    private static LogState Empty(string directory, long generation) =>
        new(
            Log(directory, generation),
            generation,
            0,
            0,
            0,
            ImmutableDictionary<string, EntityLog>.Empty,
            ImmutableList<string>.Empty
        );

    /// <summary>The state with every whole frame added that the log holds behind it, up to this length.</summary>
    private static async Task<LogState> ReadOn(LogState knownState, long length)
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
    /// The state with the frames among these bytes added, up to the first one that a crash has cut.
    /// </summary>
    private static LogState Framed(LogState knownState, byte[] bytes, long offset)
    {
        // Several frames can stand unflushed at once, so a crash can cut any of them; the first one cut ends the log.
        return Uncut(
            Frames(
                FormatVerified(knownState.Log, bytes)
            ).TakeWhile(frame => ChecksumHolds(bytes, frame))
                .Select(frame => Read(bytes, frame, knownState.Log, offset))
                .ToList(),
            bytes,
            offset
        ).Aggregate(knownState, Added);
    }

    /// <summary>These bytes of the log, where no frame of an earlier version begins them.</summary>
    private static byte[] FormatVerified(string log, byte[] bytes) =>
        bytes is [var letter, (byte)' ', ..] && EARLIER_FRAME_LETTERS.Contains((char)letter)
            ? throw new InvalidOperationException(
                $"{log} was written by an earlier version of this backend, which named an entity without its namespace. "
                + "This one names it by its full name, so that two entities of one name stay apart, and it leaves a log "
                + "it cannot read where it stands."
            )
            : bytes;

    /// <summary>
    /// The frames up to the first one with an entity whose bytes are other than written and that no later frame
    /// replaces.
    /// </summary>
    // The bytes of an entity are erased once the frame that replaces them stands on the disk, and every frame ahead of
    // that one stands there with it. So a replaced entity whose bytes are gone leaves its frame whole.
    private static IEnumerable<ReadFrame> Uncut(IReadOnlyList<ReadFrame> frames, byte[] bytes, long offset)
    {
        var replacedIds = new HashSet<(string, string, Guid)>();
        var end = frames.Count;
        for (var at = frames.Count - 1; at >= 0; at--)
        {
            if (!frames[at].Changes.All(change =>
                replacedIds.Contains((change.Folder, change.Name, change.Id)) || Stands(change, bytes, offset)
            ))
            {
                end = at;
                replacedIds.Clear();
            }
            foreach (var change in frames[at].Changes)
                replacedIds.Add((change.Folder, change.Name, change.Id));
        }
        return frames.Take(end);
    }

    /// <summary>Whether the bytes of this change are the ones written, as a removal's are.</summary>
    private static bool Stands(LoggedChange change, byte[] bytes, long offset) =>
        change.Entry.Match(
            place =>
                change.Checksum == Checksum(
                    bytes.AsSpan((int)(place.Offset - offset), place.Length)
                ),
            _ => true
        );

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
        head[0] == FRAME_LETTER && head[1] == (byte)' ' && head[FRAME_LENGTH_START - 1] == (byte)' ' && head[^1] == (byte)'\n'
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

    /// <summary>Whether the checksum at the tail of this frame holds.</summary>
    private static bool ChecksumHolds(byte[] bytes, FrameSpan frame) =>
        Encoding.ASCII.GetBytes(
            Checksum(
                Blank(
                    bytes.AsSpan((int)frame.Start, FRAME_HEAD_BYTES + frame.BodyLength)
                )
            )
        ).AsSpan()
            .SequenceEqual(
                bytes.AsSpan((int)frame.Start + FRAME_HEAD_BYTES + frame.BodyLength, CHECKSUM_DIGITS)
            );

    /// <summary>The first half of the SHA-256 of these bytes, in upper-case hexadecimal.</summary>
    private static string Checksum(ReadOnlySpan<byte> bytes) =>
        Convert.ToHexString(
            SHA256.HashData(bytes)
                .AsSpan(0, CHECKSUM_BYTES)
        );

    /// <summary>The bytes of a frame from its head to its checksum, those of its entities blank.</summary>
    private static byte[] Blank(ReadOnlySpan<byte> frameBytes)
    {
        var blankBytes = frameBytes.ToArray();
        var at = FRAME_HEAD_BYTES;
        while (at < blankBytes.Length)
        {
            var newline = Array.IndexOf(blankBytes, (byte)'\n', at);
            var lineEnd = newline < 0 ? blankBytes.Length : newline;
            var bodyLength = BodyLength(
                blankBytes.AsSpan(at, lineEnd - at)
            );
            // A spoiled line may name any length; blank up to the end, the frame fails its checksum all the same.
            var bodyEnd = (int)Math.Min(lineEnd + 1L + bodyLength, blankBytes.Length);
            at = lineEnd + 1;
            if (bodyLength > 0)
            {
                blankBytes.AsSpan(at, bodyEnd - at)
                    .Fill((byte)' ');
                at = bodyEnd + 1;
            }
        }
        return blankBytes;
    }

    /// <summary>How many bytes of an entity follow this line, zero where it names no save.</summary>
    // The line is split as it stands: the field of the length holds digits alone. So an unknown escape in another field
    // hides no length, and the frame is read whole.
    private static int BodyLength(ReadOnlySpan<byte> line) =>
        line.StartsWith("S\t"u8)
            ? BodyLength(
                Encoding.UTF8.GetString(line)
                    .Split('\t')
            )
            : 0;

    /// <summary>The length that the fields of a save name, zero where they name none.</summary>
    private static int BodyLength(string[] fields) =>
        fields is [_, _, _, _, _, var length, ..] && int.TryParse(length, out var bodyLength)
            ? Math.Max(bodyLength, 0)
            : 0;

    /// <summary>The changes and the waiting steps of this frame, in a log that holds the bytes from this offset on.</summary>
    private static ReadFrame Read(byte[] bytes, FrameSpan frame, string log, long offset)
    {
        var changes = new List<LoggedChange>();
        var waitingSteps = new List<string>();
        var fieldsFormat = new FieldsLineFormat();
        var stepFormat = new StepLineFormat(fieldsFormat);
        var at = (int)frame.Start + FRAME_HEAD_BYTES;
        var end = at + frame.BodyLength;
        while (at < end)
        {
            var newline = Array.IndexOf(bytes, (byte)'\n', at, end - at);
            var line = Encoding.UTF8.GetString(bytes, at, newline - at);
            at = newline + 1;
            switch (
                fieldsFormat.Value(line)
                    .Match(fields => fields, _ => [])
            )
            {
                case ["S", var folder, var name, var id, var version, var length, var checksum]:
                    changes.Add(
                        new LoggedChange(
                            folder,
                            name,
                            Guid.ParseExact(id, "N"),
                            new StoredPlace(
                                log,
                                Guid.ParseExact(version, "N"),
                                offset + at,
                                int.Parse(length)
                            ),
                            checksum
                        )
                    );
                    at += int.Parse(length) + 1;
                    break;
                case ["R", var folder, var name, var id]:
                    changes.Add(
                        new LoggedChange(
                            folder,
                            name,
                            Guid.ParseExact(id, "N"),
                            new None(typeof(StoredPlace)),
                            string.Empty
                        )
                    );
                    break;
                default:
                    waitingSteps.Add(
                        stepFormat.Value(line)
                            .Match(
                                _ => line,
                                _ => throw new InvalidOperationException(
                                    $"{log} holds a line that names neither a change nor a step: \"{line}\". An earlier version "
                                    + "wrote it for a directory with a control character in its path, or a later one did. The "
                                    + "log stays as it stands."
                                )
                            )
                    );
                    break;
            }
        }
        return new ReadFrame(frame.Sequence, offset + end + FRAME_TAIL_BYTES, changes, waitingSteps);
    }

    /// <summary>The state with the changes and waiting steps of one frame added.</summary>
    private static LogState Added(LogState state, ReadFrame frame)
    {
        var logs = state.EntityLogs.ToBuilder();
        foreach (var change in frame.Changes)
            logs[Path.Combine(change.Folder, change.Name)] = Changed(
                logs,
                change.Folder,
                change.Name,
                frame.Sequence,
                change.Id,
                change.Entry
            );
        return state with
        {
            Sequence = frame.Sequence,
            Length = frame.End,
            ChangeCount = state.ChangeCount + frame.Changes.Count,
            EntityLogs = logs.ToImmutable(),
            WaitingSteps = state.WaitingSteps.AddRange(frame.WaitingSteps)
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
        var format = new FieldsLineFormat();
        foreach (var change in changes)
            change.Switch(
                saved =>
                {
                    body.Write(
                        WithLineBreak(
                            format.Line(
                                [
                                    "S",
                                    saved.Directory,
                                    saved.Name,
                                    $"{saved.Id:N}",
                                    $"{saved.Version:N}",
                                    $"{saved.Body.Length}",
                                    Checksum(saved.Body)
                                ]
                            )
                        )
                    );
                    body.Write(saved.Body);
                    body.WriteByte((byte)'\n');
                },
                removed =>
                    body.Write(
                        WithLineBreak(
                            format.Line(
                                ["R", removed.Directory, removed.Name, $"{removed.Id:N}"]
                            )
                        )
                    )
            );
        foreach (var line in waitingSteps)
            body.Write(
                WithLineBreak(line)
            );
        using var frame = new MemoryStream();
        frame.Write(
            Encoding.ASCII.GetBytes($"{FRAME_LETTER} {sequence:D19} {body.Length:D19}\n")
        );
        body.WriteTo(frame);
        frame.Write(
            Encoding.ASCII.GetBytes(
                Checksum(
                    Blank(
                        frame.GetBuffer()
                            .AsSpan(0, (int)frame.Length)
                    )
                )
            )
        );
        frame.WriteByte((byte)'\n');
        return frame.ToArray();
    }

    /// <summary>The bytes of a line and its line break.</summary>
    private static byte[] WithLineBreak(string line) => Encoding.UTF8.GetBytes($"{line}\n");

    /// <summary>The number these decimal digits spell, or <see cref="None"/> where they spell none.</summary>
    private static OneOf<long, None> Number(ReadOnlySpan<byte> digits) =>
        Utf8Parser.TryParse(digits, out long number, out var digitCount) && digitCount == digits.Length
            ? number
            : new None(typeof(long));

    /// <summary>What is known of a log: its latest state, behind the gate, and how far it stands on the disk.</summary>
    private sealed record KnownLog(
        SemaphoreSlim Gate,
        StrongBox<OneOf<LogState, None>> Latest,
        StrongBox<(string Log, long Length)> FlushedPart
    );

    /// <summary>A frame within bytes read from the log.</summary>
    private sealed record FrameSpan(long Start, long Sequence, int BodyLength);

    /// <summary>What one frame changes and leaves waiting, and where it ends in the log.</summary>
    private sealed record ReadFrame(
        long Sequence,
        long End,
        IReadOnlyList<LoggedChange> Changes,
        IReadOnlyList<string> WaitingSteps
    );

    /// <summary>One entity saved or removed, with the checksum of the bytes of a save.</summary>
    private sealed record LoggedChange(
        string Folder,
        string Name,
        Guid Id,
        OneOf<StoredPlace, None> Entry,
        string Checksum
    );
}
