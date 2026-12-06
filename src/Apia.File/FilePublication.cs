using Apia;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using OneOf;

namespace Apia.File;

/// <summary>
/// The publication of one directory: staged files move over their targets together while readers wait, then
/// what no reader waits on is overwritten and deleted, and the rest stays recorded until a later publication
/// finds its readers gone; the next run finishes or discards an interrupted publication.
/// </summary>
/// <param name="directory">The directory whose files the publication moves.</param>
/// <param name="visible">The turn readers share and the moves take alone.</param>
public sealed class FilePublication(string directory, IGuard visible) : IPublication
{
    private const string Complete = ".";
    private readonly string record = Path.Combine(directory, ".apia.publication");
    private readonly string recording = Path.Combine(directory, ".apia.publication.written");
    private readonly string deferred = Path.Combine(directory, ".apia.deferred");
    private readonly string deferring = Path.Combine(directory, ".apia.deferred.written");
    private readonly List<OneOf<PendingMove, Erasure, Leftover>> staged = new();

    public void Stage(OneOf<PendingMove, Erasure, Leftover> step) => staged.Add(step);

    public async Task Publish()
    {
        if (staged.Count > 0)
            await Move();
        await Settle();
    }

    public Task Discard()
    {
        foreach (var move in Moves(staged))
            Delete(move.Pending);
        staged.Clear();
        return Task.CompletedTask;
    }

    public Task Resume()
        => Unfinished()
            ? visible.Outcome(Finish)
            : Task.CompletedTask;

    public bool Unfinished() => System.IO.File.Exists(record);

    /// <summary>
    /// Records the staged steps beside every step an earlier publication kept, then moves the files while
    /// readers wait.
    /// </summary>
    private async Task Move()
    {
        await Write(
            record,
            recording,
            staged.Select(Line).Concat(Later(Steps(await Lines(deferred))).Select(WaitingLine)).Append(Complete));
        // Once recorded, the staged files belong to the record: a move that fails here leaves them for the
        // next run to finish, and a discard that follows deletes none of them.
        staged.Clear();
        await visible.Outcome(Finish);
    }

    /// <summary>
    /// Moves the files a complete record names and keeps its steps as the ones that wait on readers; an
    /// incomplete record, which only an earlier version leaves, is discarded with its files.
    /// </summary>
    private async Task<Written> Finish()
    {
        if (!System.IO.File.Exists(record))
            return new Written();
        var recorded = await System.IO.File.ReadAllLinesAsync(record);
        if (recorded.LastOrDefault() != Complete)
        {
            foreach (var move in Moves(Steps(recorded)))
                Delete(move.Pending);
            System.IO.File.Delete(record);
            return new Written();
        }
        foreach (var move in Moves(Steps(recorded)).Where(move => System.IO.File.Exists(move.Pending)))
            System.IO.File.Move(move.Pending, move.Target, overwrite: true);
        // The record already holds every step that waits, so it becomes the list of them in one move; a
        // record the system refuses to move throws, since left standing it would finish its steps again.
        System.IO.File.Move(record, deferred, overwrite: true);
        return new Written();
    }

    /// <summary>
    /// Overwrites and deletes what the steps that wait name, once their readers have finished, and records
    /// the steps still waiting. Only a commit settles, inside its turn, so no two settle at once.
    /// </summary>
    private async Task Settle()
    {
        var waiting = Later(Steps(await Lines(deferred))).Distinct().ToList();
        var held = waiting
            .Select(Waiting)
            .GroupBy(readers => readers.Type)
            .ToDictionary(type => type.Key, type => Held(type.Key, type.Max(readers => readers.Generation)));
        var due = waiting.Where(step => held[Waiting(step).Type].All(generation => generation > Waiting(step).Generation)).ToList();
        if (due.Count == 0)
            return;
        foreach (var erased in Erasures(due).GroupBy(erasure => erasure.File).Where(erased => System.IO.File.Exists(erased.Key)))
            Erase(erased.Key, erased.ToList());
        foreach (var leftover in Leftovers(due))
            Delete(leftover.File);
        await Keep(
            waiting
                .Except(due)
                .Concat(Leftovers(due).Where(leftover => System.IO.File.Exists(leftover.File)).Select<Leftover, OneOf<Erasure, Leftover>>(leftover => leftover))
                .ToList());
    }

    /// <summary>The generations up to this one whose marks a reader of the type holds open.</summary>
    private IReadOnlyList<long> Held(string type, long last)
        => Directory.Exists(directory)
            ? Directory.EnumerateFiles(directory, $"{type}.*.reading")
                .SelectMany(mark => Generations(mark, type).Where(generation => generation <= last && !Unheld(mark)))
                .ToList()
            : Array.Empty<long>();

    /// <summary>The generation a mark file names, none where its name holds none.</summary>
    private static IEnumerable<long> Generations(string mark, string type)
        => long.TryParse(Path.GetFileName(mark)[(type.Length + 1)..^".reading".Length], out var generation)
            ? new[] { generation }
            : Array.Empty<long>();

    /// <summary>Whether no reader holds this mark open.</summary>
    private static bool Unheld(string mark)
    {
        try
        {
            using var alone = new FileStream(mark, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            return true;
        }
        catch (FileNotFoundException)
        {
            return true;
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>The lines of a file, none where it is absent.</summary>
    private static async Task<IReadOnlyList<string>> Lines(string path)
        => System.IO.File.Exists(path)
            ? await System.IO.File.ReadAllLinesAsync(path)
            : Array.Empty<string>();

    /// <summary>Records the steps still waiting, or deletes the list where none do.</summary>
    private Task Keep(IReadOnlyCollection<OneOf<Erasure, Leftover>> waiting)
    {
        if (waiting.Count > 0)
            return Write(deferred, deferring, waiting.Select(WaitingLine));
        System.IO.File.Delete(deferred);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Writes these lines beside a file, flushed to the disk, and moves them over it, so that the file holds
    /// either all of them or what it held before.
    /// </summary>
    private async Task Write(string path, string beside, IEnumerable<string> lines)
    {
        Directory.CreateDirectory(directory);
        try
        {
            await using (var stream = System.IO.File.Open(beside, FileMode.Create, FileAccess.Write))
            {
                await using var writer = new StreamWriter(stream);
                foreach (var line in lines)
                    await writer.WriteLineAsync(line);
                await writer.FlushAsync();
                stream.Flush(flushToDisk: true);
            }
            System.IO.File.Move(beside, path, overwrite: true);
        }
        catch
        {
            Delete(beside);
            throw;
        }
    }

    /// <summary>The line a step that waits on readers is recorded as.</summary>
    private static string WaitingLine(OneOf<Erasure, Leftover> step)
        => step.Match(erasure => Line(erasure), leftover => Line(leftover));

    /// <summary>The line a step is recorded as, its kind in the first field.</summary>
    private static string Line(OneOf<PendingMove, Erasure, Leftover> step)
        => step.Match(
            move => $"M\t{move.Pending}\t{move.Target}",
            erasure => $"E\t{erasure.File}\t{erasure.Offset}\t{erasure.Length}\t{erasure.Waiting.Type}\t{erasure.Waiting.Generation}",
            leftover => $"L\t{leftover.File}\t{leftover.Waiting.Type}\t{leftover.Waiting.Generation}");

    /// <summary>Every step the lines name, each by its first field.</summary>
    private static IEnumerable<OneOf<PendingMove, Erasure, Leftover>> Steps(IEnumerable<string> lines)
        => lines
            .Select(line => line.Split('\t'))
            .Where(fields => fields is ["M", _, _] or ["E", _, _, _, _, _] or ["L", _, _, _])
            .Select<string[], OneOf<PendingMove, Erasure, Leftover>>(fields => fields[0] switch
            {
                "M" => new PendingMove(fields[1], fields[2]),
                "E" => new Erasure(fields[1], long.Parse(fields[2]), int.Parse(fields[3]), new Readers(fields[4], long.Parse(fields[5]))),
                _ => new Leftover(fields[1], new Readers(fields[2], long.Parse(fields[3])))
            });

    private static IEnumerable<PendingMove> Moves(IEnumerable<OneOf<PendingMove, Erasure, Leftover>> steps)
        => steps.SelectMany(step => step.Match(move => new[] { move }, _ => Array.Empty<PendingMove>(), _ => Array.Empty<PendingMove>()));

    /// <summary>The steps that wait on readers, in order.</summary>
    private static IEnumerable<OneOf<Erasure, Leftover>> Later(IEnumerable<OneOf<PendingMove, Erasure, Leftover>> steps)
        => steps.SelectMany(step => step.Match(
            _ => Array.Empty<OneOf<Erasure, Leftover>>(),
            erasure => new OneOf<Erasure, Leftover>[] { erasure },
            leftover => new OneOf<Erasure, Leftover>[] { leftover }));

    private static IEnumerable<Erasure> Erasures(IEnumerable<OneOf<Erasure, Leftover>> steps)
        => steps.SelectMany(step => step.Match(erasure => new[] { erasure }, _ => Array.Empty<Erasure>()));

    private static IEnumerable<Leftover> Leftovers(IEnumerable<OneOf<Erasure, Leftover>> steps)
        => steps.SelectMany(step => step.Match(_ => Array.Empty<Leftover>(), leftover => new[] { leftover }));

    private static Readers Waiting(OneOf<Erasure, Leftover> step)
        => step.Match(erasure => erasure.Waiting, leftover => leftover.Waiting);

    /// <summary>Overwrites these bytes of one file with spaces, front to back, and flushes them to the disk.</summary>
    private static void Erase(string file, IReadOnlyCollection<Erasure> erasures)
    {
        var spaces = new byte[erasures.Max(erasure => erasure.Length)];
        Array.Fill(spaces, (byte)' ');
        using var stream = new FileStream(file, FileMode.Open, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
        foreach (var erasure in erasures.OrderBy(erasure => erasure.Offset))
        {
            stream.Seek(erasure.Offset, SeekOrigin.Begin);
            stream.Write(spaces, 0, erasure.Length);
        }
        stream.Flush(flushToDisk: true);
    }

    private static void Delete(string path)
    {
        try
        {
            System.IO.File.Delete(path);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
