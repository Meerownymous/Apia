using Apia;

namespace Apia.File;

/// <summary>
/// Shared use of one of a directory's lock files. Any number of callers have it at once and none waits
/// for another, while a <see cref="DirectoryExclusiveUse"/> of the same file has it alone: it is kept
/// out while this is held, and keeps this out while it has the file itself.
/// </summary>
public sealed class DirectorySharedUse(string directory, string name) : ISharedUse
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    public async Task<TOutcome> Outcome<TOutcome>(Func<Task<TOutcome>> work)
    {
        await using var held = await Held(Path.Combine(directory, name));
        return await work();
    }

    private async Task<FileStream> Held(string path)
    {
        Directory.CreateDirectory(directory);
        var waited = TimeSpan.Zero;
        while (true)
        {
            if (Opened(path) is { } held)
                return held;
            if (waited >= Patience)
                throw new TimeoutException(
                    $"A sole holder of {directory} has kept {name} for longer than {Patience}. A read of "
                    + "this directory is waiting on it.");
            await Task.Delay(TimeSpan.FromMilliseconds(5));
            waited += TimeSpan.FromMilliseconds(5);
        }
    }

    /// <summary>The lock file opened alongside every other shared holder, or nothing while one holds it alone.</summary>
    private static FileStream? Opened(string path)
    {
        try
        {
            return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.ReadWrite);
        }
        catch (IOException)
        {
            return default;
        }
        catch (UnauthorizedAccessException)
        {
            return default;
        }
    }
}
