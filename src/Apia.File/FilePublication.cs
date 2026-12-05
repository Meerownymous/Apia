using OneOf;

namespace Apia.File;

/// <summary>
/// The publication of one directory: staged files move over their targets together, then what no reader waits
/// on is overwritten and deleted, and the rest stays recorded until a later publication finds its readers
/// gone; the next run finishes or discards an interrupted publication.
/// </summary>
public sealed class FilePublication(string directory) : IPublication
{
    private const string Complete = ".";
    private readonly string record = Path.Combine(directory, ".apia.publication");
    private readonly string deferred = Path.Combine(directory, ".apia.deferred");
    private readonly List<OneOf<PendingMove, Erasure, Leftover>> staged = new();

    public void Stage(OneOf<PendingMove, Erasure, Leftover> step) => staged.Add(step);

    public async Task Publish()
    {
        if (staged.Count == 0 && !System.IO.File.Exists(deferred))
            return;
        await Record(staged);
        // Once recorded, the staged files belong to the record: a move that fails here leaves them for the
        // next run to finish, and a discard that follows deletes none of them.
        var recorded = staged.ToList();
        staged.Clear();
        await Finish(recorded);
    }

    public Task Discard()
    {
        foreach (var move in Moves(staged))
            Delete(move.Pending);
        staged.Clear();
        return Task.CompletedTask;
    }

    public async Task Resume()
    {
        if (!System.IO.File.Exists(record))
            return;
        var recorded = await System.IO.File.ReadAllLinesAsync(record);
        if (recorded.LastOrDefault() == Complete)
        {
            await Finish(Steps(recorded).ToList());
            return;
        }
        foreach (var move in Moves(Steps(recorded)))
            Delete(move.Pending);
        Forget();
    }

    public bool Unfinished() => System.IO.File.Exists(record);

    /// <summary>
    /// Moves every file, then settles what waits on readers, this publication's and what earlier ones kept,
    /// records what still waits and forgets the publication.
    /// </summary>
    private async Task Finish(IReadOnlyCollection<OneOf<PendingMove, Erasure, Leftover>> steps)
    {
        foreach (var move in Moves(steps).Where(move => System.IO.File.Exists(move.Pending)))
            System.IO.File.Move(move.Pending, move.Target, overwrite: true);
        await Keep(Settled(Later(steps).Concat(await Kept()).Distinct().ToList()));
        Forget();
    }

    /// <summary>
    /// The steps whose readers still read, once every step whose readers have finished is done: its bytes
    /// overwritten or its file deleted.
    /// </summary>
    private List<OneOf<Erasure, Leftover>> Settled(IReadOnlyCollection<OneOf<Erasure, Leftover>> steps)
    {
        var finished = steps
            .Select(Waiting)
            .Distinct()
            .ToDictionary(readers => readers, Finished);
        var due = steps.Where(step => finished[Waiting(step)]).ToList();
        foreach (var erased in Erasures(due).GroupBy(erasure => erasure.File).Where(erased => System.IO.File.Exists(erased.Key)))
            Erase(erased.Key, erased.ToList());
        return steps
            .Where(step => !finished[Waiting(step)])
            .Concat(Leftovers(due).Where(leftover => !Deleted(leftover.File)).Select(OneOf<Erasure, Leftover>.FromT1))
            .ToList();
    }

    /// <summary>Whether every reader of these states has let go of its mark; a missing mark has no reader.</summary>
    private bool Finished(Readers readers)
        => !Directory.Exists(directory)
           || Directory.EnumerateFiles(directory, $"{readers.Type}.*.reading")
               .Where(mark => Generation(mark, readers.Type) <= readers.Generation)
               .All(Unheld);

    /// <summary>The generation a mark file names, or past every generation where its name holds none.</summary>
    private static long Generation(string mark, string type)
        => long.TryParse(Path.GetFileName(mark)[(type.Length + 1)..^".reading".Length], out var generation)
            ? generation
            : long.MaxValue;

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

    /// <summary>The steps an earlier publication kept for later.</summary>
    private async Task<IEnumerable<OneOf<Erasure, Leftover>>> Kept()
        => System.IO.File.Exists(deferred)
            ? Later(Steps(await System.IO.File.ReadAllLinesAsync(deferred)))
            : Array.Empty<OneOf<Erasure, Leftover>>();

    /// <summary>Records the steps that still wait, flushed to the disk, or deletes the record where none do.</summary>
    private async Task Keep(IReadOnlyCollection<OneOf<Erasure, Leftover>> waiting)
    {
        if (waiting.Count == 0)
            System.IO.File.Delete(deferred);
        else
            await Written(deferred, waiting.Select(step => step.Match(erasure => Line(erasure), leftover => Line(leftover))));
    }

    private async Task Record(IEnumerable<OneOf<PendingMove, Erasure, Leftover>> steps)
    {
        Directory.CreateDirectory(directory);
        await Written(record, steps.Select(Line).Append(Complete));
    }

    /// <summary>Writes these lines to a file, flushed to the disk.</summary>
    private static async Task Written(string path, IEnumerable<string> lines)
    {
        await using var stream = System.IO.File.Open(path, FileMode.Create, FileAccess.Write);
        await using var writer = new StreamWriter(stream);
        foreach (var line in lines)
            await writer.WriteLineAsync(line);
        await writer.FlushAsync();
        stream.Flush(flushToDisk: true);
    }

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
            .Select(fields => fields[0] switch
            {
                "M" => OneOf<PendingMove, Erasure, Leftover>.FromT0(new PendingMove(fields[1], fields[2])),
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

    /// <summary>Whether the file is gone, deleted here or before.</summary>
    private static bool Deleted(string file)
    {
        Delete(file);
        return !System.IO.File.Exists(file);
    }

    /// <summary>
    /// Deletes the record and throws where the system refuses: a record left standing would finish its steps
    /// again on every later run.
    /// </summary>
    private void Forget() => System.IO.File.Delete(record);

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
