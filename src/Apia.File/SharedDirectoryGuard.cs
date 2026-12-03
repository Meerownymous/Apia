using Apia;
using Apia.Memory.Store;

namespace Apia.File;

/// <summary>
/// One of a directory's lock files, taken together with every other reader: any number of callers hold
/// it at the same instant and none waits for another. A <see cref="DirectoryGuard"/> over the same file
/// takes it alone, and the two keep each other out — readers wait while that one has the file, and it
/// waits while any reader has it. That is what lets work whose one constraint is to stay clear of an
/// indivisible step wait for that step and run freely beside everything else.
/// </summary>
public sealed class SharedDirectoryGuard(string directory, string name) : IGuard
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
