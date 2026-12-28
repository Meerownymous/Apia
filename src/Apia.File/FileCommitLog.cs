using System.Buffers.Text;
using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using OneOf;
using Apia;

namespace Apia.File;

/// <summary>Commit log of one directory, in <c>.apia.&lt;generation&gt;.log</c>.</summary>
// Throws InvalidOperationException for a log of an earlier version.
public sealed class FileCommitLog : CommitLogEnvelope
{
    // A log starts with a head, which names the sequence that the log starts at. Each commit adds a frame.
    // A frame has a head with its sequence and length, then the changed entities with their bytes, the steps that wait
    // for readers, and a checksum. A frame that was cut short ends the log.
    // The bytes of an entity are erased once a later frame replaces them. So the checksum of a frame counts them as
    // blank, and each entity has a checksum of its own.
    private const char FRAME_LETTER = 'H';
    // The letters that began the frames of earlier versions, which named an entity without its namespace.
    private const string EARLIER_FRAME_LETTERS = "FG";
    // The number of digits of the largest long.
    private const int LONG_DIGITS = 19;
    // The head of a log: the sequence it starts at and a newline.
    private const int HEAD_BYTES = LONG_DIGITS + 1;
    // Where the sequence starts in the head of a frame, after the letter and a space.
    private const int FRAME_SEQUENCE_START = 2;
    // Where the length starts in the head of a frame, after the sequence and a space.
    private const int FRAME_LENGTH_START = FRAME_SEQUENCE_START + LONG_DIGITS + 1;
    // The head of a frame, with the newline at its end.
    private const int FRAME_HEAD_BYTES = FRAME_LENGTH_START + LONG_DIGITS + 1;
    // A frame has the first half of a SHA-256 over its head and changes, written as two digits for each byte.
    private const int CHECKSUM_BYTES = 16;
    private const int CHECKSUM_DIGITS = 2 * CHECKSUM_BYTES;
    // The tail of a frame: its checksum and a newline.
    private const int FRAME_TAIL_BYTES = CHECKSUM_DIGITS + 1;

    /// <summary>Commit log with nothing read yet.</summary>
    public FileCommitLog(string directory)
        : this(
            directory,
            new KnownLog(
                new SemaphoreSlim(1, 1),
                new StrongBox<OneOf<LogState, None>>(new None(typeof(LogState))),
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
            var knownState = StateOfNewestLog(
                directory,
                known.Latest.Value.Match(
                    state => state,
                    _ =>
                        Empty(
                            directory,
                            NewestGenerationOrZero(directory)
                        )
                )
            );
            var file = new FileInfo(knownState.Log);
            var length = file.Exists ? file.Length : 0;
            var readState = length > knownState.Length ? await ExtendedByNewFrames(knownState, length) : knownState;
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
        var frame = FrameBytes(basis.Sequence + 1, changes, waitingSteps);
        WriteFrameAfter(directory, basis, frame);
        // The state names places in the log, so it is remembered only once the bytes are written.
        await Remember(
            known,
            ExtendedByFrame(
                basis,
                FrameContents(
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
        // The merge that wrote the head of a log has already flushed it to the disk.
        if (state.Length <= HEAD_BYTES || (state.Log, state.Length) == known.FlushedPart.Value)
            return;
        FlushIfPresent(state.Log);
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
                LogPath(directory, basis.Generation + 1)
            );
        }
        catch
        {
            System.IO.File.Delete(pendingPath);
            throw;
        }
    }

    private static void WriteFrameAfter(string directory, LogState basis, byte[] frame)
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
            // Bytes after the state are a frame that a crash has cut short.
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
            // A frame that may be incomplete is removed again, so the log ends where the given state ends.
            RandomAccess.SetLength(log, basis.Length);
            throw;
        }
    }

    private static async Task Remember(KnownLog known, LogState state)
    {
        await known.Gate.WaitAsync();
        known.Latest.Value = state;
        known.Gate.Release();
    }

    private static void FlushIfPresent(string path)
    {
        try
        {
            using var log = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite | FileShare.Delete);
            log.Flush(flushToDisk: true);
        }
        catch (FileNotFoundException)
        {
            // A merge has deleted the log since it was looked up.
        }
    }

    private static string LogPath(string directory, long generation) => Path.Combine(directory, $".apia.{generation}.log");

    private static long NewestGenerationOrZero(string directory) =>
        Directory.Exists(directory)
            ? Directory.EnumerateFiles(directory, ".apia.*.log")
                .Select(log => Path.GetFileName(log)[".apia.".Length..^".log".Length])
                .Select(generation => long.TryParse(generation, out var number) ? number : 0)
                .DefaultIfEmpty(0)
                .Max()
            : 0;

    private static LogState StateOfNewestLog(string directory, LogState knownState)
    {
        var generation = knownState.Generation;
        // Logs are deleted oldest first, so if this log is gone, the files are searched for the newest one.
        // The next generation is checked first. If it is missing and this log is still there afterwards, this log is
        // the newest.
        while (System.IO.File.Exists(
            LogPath(directory, generation + 1)
        ))
            generation++;
        if (!System.IO.File.Exists(
            LogPath(directory, generation)
        ))
            generation = NewestGenerationOrZero(directory);
        return generation == knownState.Generation ? knownState : Empty(directory, generation);
    }

    private static LogState Empty(string directory, long generation) =>
        new(
            LogPath(directory, generation),
            generation,
            0,
            0,
            0,
            ImmutableDictionary<string, EntityLog>.Empty,
            ImmutableList<string>.Empty
        );

    private static async Task<LogState> ExtendedByNewFrames(LogState knownState, long length)
    {
        var bytes = new byte[length - knownState.Length];
        await using (var log = new FileStream(knownState.Log, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
        {
            log.Seek(knownState.Length, SeekOrigin.Begin);
            await log.ReadExactlyAsync(bytes);
        }
        return knownState.Length == 0
            ? ReadFromStart(knownState, bytes)
            : ExtendedByUndamagedFrames(knownState, bytes, knownState.Length);
    }

    private static LogState ReadFromStart(LogState knownState, byte[] bytes) =>
        bytes.Length >= HEAD_BYTES
            ? NumberOrNone(
                bytes.AsSpan(0, LONG_DIGITS)
            ).Match(
                sequence =>
                    ExtendedByUndamagedFrames(
                        knownState with { Sequence = sequence, Length = HEAD_BYTES },
                        bytes.AsSpan(HEAD_BYTES)
                            .ToArray(),
                        HEAD_BYTES
                    ),
                _ => knownState
            )
            : knownState;

    private static LogState ExtendedByUndamagedFrames(LogState knownState, byte[] bytes, long offset)
    {
        // Several frames can wait for a flush at once, so a crash can damage any of them. The first damaged one ends
        // the log.
        return FramesBeforeDamage(
            CompleteFrames(
                CurrentFormatOrThrow(knownState.Log, bytes)
            ).TakeWhile(frame => ChecksumHolds(bytes, frame))
                .Select(frame => FrameContents(bytes, frame, knownState.Log, offset))
                .ToList(),
            bytes,
            offset
        ).Aggregate(knownState, ExtendedByFrame);
    }

    private static byte[] CurrentFormatOrThrow(string log, byte[] bytes) =>
        bytes is [var letter, (byte)' ', ..] && EARLIER_FRAME_LETTERS.Contains((char)letter)
            ? throw new InvalidOperationException(
                $"{log} was written by an earlier version of this backend, which named an entity without its namespace. "
                + "This one names it by its full name, so that two entities of one name stay apart, and it leaves a log "
                + "it cannot read where it stands."
            )
            : bytes;

    private static IEnumerable<ReadFrame> FramesBeforeDamage(IReadOnlyList<ReadFrame> frames, byte[] bytes, long offset)
    {
        // A frame is damaged if the bytes of an entity have changed and no later frame replaces them.
        var replacedIds = new HashSet<(string, string, Guid)>();
        var end = frames.Count;
        for (var at = frames.Count - 1; at >= 0; at--)
        {
            // The bytes of an entity are erased only after the frame that replaces them is on the disk, and all earlier
            // frames are there too. So a frame whose replaced bytes are gone still counts as complete.
            if (!frames[at].Changes.All(change =>
                replacedIds.Contains((change.Folder, change.Name, change.Id)) || IsUndamaged(change, bytes, offset)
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

    private static bool IsUndamaged(LoggedChange change, byte[] bytes, long offset) =>
        // A removal has no bytes that could be damaged.
        change.Entry.Match(
            place =>
                change.Checksum == HalfSha256Digits(
                    bytes.AsSpan((int)(place.Offset - offset), place.Length)
                ),
            _ => true
        );

    private static IReadOnlyList<FrameSpan> CompleteFrames(byte[] bytes)
    {
        var frames = new List<FrameSpan>();
        var at = 0L;
        var reading = true;
        while (reading)
            reading = CompleteFrameOrNone(bytes, at)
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

    private static OneOf<FrameSpan, None> CompleteFrameOrNone(byte[] bytes, long at) =>
        bytes.Length - at >= FRAME_HEAD_BYTES
            ? FrameOrNone(
                bytes.AsSpan((int)at, FRAME_HEAD_BYTES),
                at
            ).Match(
                frame => bytes.Length - at >= FRAME_HEAD_BYTES + frame.BodyLength + FRAME_TAIL_BYTES
                    ? OneOf<FrameSpan, None>.FromT0(frame)
                    : new None(typeof(FrameSpan)),
                none => none
            )
            : new None(typeof(FrameSpan));

    private static OneOf<FrameSpan, None> FrameOrNone(ReadOnlySpan<byte> head, long at) =>
        head[0] == FRAME_LETTER && head[1] == (byte)' ' && head[FRAME_LENGTH_START - 1] == (byte)' ' && head[^1] == (byte)'\n'
            ? FrameOrNone(
                NumberOrNone(
                    head.Slice(FRAME_SEQUENCE_START, LONG_DIGITS)
                ),
                NumberOrNone(
                    head.Slice(FRAME_LENGTH_START, LONG_DIGITS)
                ),
                at
            )
            : new None(typeof(FrameSpan));

    private static OneOf<FrameSpan, None> FrameOrNone(OneOf<long, None> sequence, OneOf<long, None> length, long at) =>
        sequence.Match(
            sequence =>
                length.Match(
                    bytes =>
                        bytes <= int.MaxValue
                            ? OneOf<FrameSpan, None>.FromT0(new FrameSpan(at, sequence, (int)bytes))
                            : new None(typeof(FrameSpan)),
                    none => none
                ),
            none => none
        );

    private static bool ChecksumHolds(byte[] bytes, FrameSpan frame) =>
        Encoding.ASCII.GetBytes(
            HalfSha256Digits(
                WithBlankBodies(
                    bytes.AsSpan((int)frame.Start, FRAME_HEAD_BYTES + frame.BodyLength)
                )
            )
        ).AsSpan()
            .SequenceEqual(
                bytes.AsSpan((int)frame.Start + FRAME_HEAD_BYTES + frame.BodyLength, CHECKSUM_DIGITS)
            );

    private static string HalfSha256Digits(ReadOnlySpan<byte> bytes) =>
        Convert.ToHexString(
            SHA256.HashData(bytes)
                .AsSpan(0, CHECKSUM_BYTES)
        );

    private static byte[] WithBlankBodies(ReadOnlySpan<byte> frameBytes)
    {
        var blankBytes = frameBytes.ToArray();
        var at = FRAME_HEAD_BYTES;
        while (at < blankBytes.Length)
        {
            var newline = Array.IndexOf(blankBytes, (byte)'\n', at);
            var lineEnd = newline < 0 ? blankBytes.Length : newline;
            var bodyLength = BodyLengthOrZero(
                blankBytes.AsSpan(at, lineEnd - at)
            );
            // A damaged line may name any length. Blanks up to the end are fine then, for the checksum of the frame
            // fails anyway.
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

    private static int BodyLengthOrZero(ReadOnlySpan<byte> line) =>
        // Escapes stay unresolved, so an unknown one in another field does not hide the length.
        line.StartsWith("S\t"u8)
            ? BodyLengthOrZero(
                Encoding.UTF8.GetString(line)
                    .Split('\t')
            )
            : 0;

    private static int BodyLengthOrZero(string[] fields) =>
        fields is [_, _, _, _, _, var length, ..] && int.TryParse(length, out var bodyLength)
            ? Math.Max(bodyLength, 0)
            : 0;

    private static ReadFrame FrameContents(byte[] bytes, FrameSpan frame, string log, long offset)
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

    private static LogState ExtendedByFrame(LogState state, ReadFrame frame)
    {
        var logs = state.EntityLogs.ToBuilder();
        foreach (var change in frame.Changes)
            logs[Path.Combine(change.Folder, change.Name)] = WithChange(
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

    private static EntityLog WithChange(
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

    private static byte[] FrameBytes(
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
                                    HalfSha256Digits(saved.Body)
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
                            format.Line(["R", removed.Directory, removed.Name, $"{removed.Id:N}"])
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
                HalfSha256Digits(
                    WithBlankBodies(
                        frame.GetBuffer()
                            .AsSpan(0, (int)frame.Length)
                    )
                )
            )
        );
        frame.WriteByte((byte)'\n');
        return frame.ToArray();
    }

    private static byte[] WithLineBreak(string line) => Encoding.UTF8.GetBytes($"{line}\n");

    private static OneOf<long, None> NumberOrNone(ReadOnlySpan<byte> digits) =>
        Utf8Parser.TryParse(digits, out long number, out var digitCount) && digitCount == digits.Length
            ? number
            : new None(typeof(long));

    /// <summary>Latest state of a log, the gate that protects it, and the part already on the disk.</summary>
    private sealed record KnownLog(
        SemaphoreSlim Gate,
        StrongBox<OneOf<LogState, None>> Latest,
        StrongBox<(string Log, long Length)> FlushedPart
    );

    /// <summary>Position of a frame in the bytes read from the log.</summary>
    private sealed record FrameSpan(long Start, long Sequence, int BodyLength);

    /// <summary>Changes and waiting steps of a frame, and where it ends in the log.</summary>
    private sealed record ReadFrame(
        long Sequence,
        long End,
        IReadOnlyList<LoggedChange> Changes,
        IReadOnlyList<string> WaitingSteps
    );

    /// <summary>Saved or removed entity, with the checksum of its bytes if saved.</summary>
    private sealed record LoggedChange(
        string Folder,
        string Name,
        Guid Id,
        OneOf<StoredPlace, None> Entry,
        string Checksum
    );
}
