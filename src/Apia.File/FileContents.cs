using Apia.Memory.Blobs;

namespace Apia.File;

/// <summary>Contents that keep the raw data of each location in its own file.</summary>
public sealed class FileContents(string directory)
    : ContentsEnvelope(
        (location, raw) =>
        {
            Directory.CreateDirectory(directory);
            return Write(
                Placed(directory, location),
                raw
            );
        },
        location => Stream(directory, location),
        (location, size) =>
            new SizeVerifyingUpload(
                new FileUpload(
                    Path.Combine(directory, $"{location:N}.parts"),
                    Path.Combine(directory, $"{location:N}.arriving"),
                    Path.Combine(directory, $"{location:N}.complete")
                ),
                size
            ),
        locations => Remove(directory, locations)
    )
{
    private const int CHUNK_BYTES = 80 * 1024;

    private static async Task Write(string path, Stream raw)
    {
        var chunk = new byte[CHUNK_BYTES];
        var filledBytes = await FilledLength(raw, chunk);
        var skipsDriveCache = FitsInOneChunk(filledBytes);
        await using var file = new FileStream(
            path,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            0,
            skipsDriveCache ? FileOptions.Asynchronous | FileOptions.WriteThrough : FileOptions.Asynchronous
        );
        while (filledBytes > 0)
        {
            await file.WriteAsync(
                chunk.AsMemory(0, filledBytes)
            );
            filledBytes = filledBytes == CHUNK_BYTES ? await FilledLength(raw, chunk) : 0;
        }
        if (!skipsDriveCache)
            file.Flush(flushToDisk: true);
    }

    private static bool FitsInOneChunk(int filledBytes) => filledBytes is > 0 and < CHUNK_BYTES;

    private static Task<Stream> Stream(string directory, Guid location)
    {
        Stream opened;
        try
        {
            opened = Opened(
                Placed(directory, location)
            );
        }
        catch (FileNotFoundException)
        {
            opened = JoinedParts(
                location,
                Path.Combine(directory, $"{location:N}.complete")
            );
        }
        catch (DirectoryNotFoundException exception)
        {
            throw MissingRawDataException(location, exception);
        }
        return Task.FromResult(opened);
    }

    private static FileStream Opened(string path) =>
        new(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read | FileShare.Delete,
            CHUNK_BYTES,
            useAsync: true
        );

    private static Stream JoinedParts(Guid location, string partsDirectory)
    {
        try
        {
            var partBytes = new DirectoryInfo(partsDirectory)
                .EnumerateFiles()
                .Select(part => part.Length)
                .ToList();
            return new ReopeningStream(
                partBytes.Sum(),
                System.IO.Stream.Null,
                position =>
                    Task.FromResult(
                        PartFromPosition(location, partsDirectory, partBytes.Max(), position)
                    )
            );
        }
        catch (DirectoryNotFoundException exception)
        {
            throw MissingRawDataException(location, exception);
        }
    }

    private static Stream PartFromPosition(Guid location, string partsDirectory, long partBytes, long position)
    {
        try
        {
            var part = Opened(
                Path.Combine(partsDirectory, $"{position / partBytes}")
            );
            part.Position = position % partBytes;
            return part;
        }
        catch (IOException exception)
        {
            throw MissingRawDataException(location, exception);
        }
    }

    private static InvalidOperationException MissingRawDataException(Guid location, Exception exception) =>
        new(
            $"No raw data lies under {location}: a commit has replaced or deleted the blob it belonged to "
            + "since that blob was read. Read the blob again.",
            exception
        );

    private static Task Remove(string directory, IReadOnlyCollection<Guid> locations)
    {
        foreach (var location in locations)
        {
            Delete(
                Placed(directory, location)
            );
            foreach (var state in new[] { "parts", "arriving", "complete" })
                DeleteDirectory(
                    Path.Combine(directory, $"{location:N}.{state}")
                );
        }
        return Task.CompletedTask;
    }

    private static string Placed(string directory, Guid location) => Path.Combine(directory, $"{location:N}.content");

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

    private static void DeleteDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path))
                Directory.Delete(path, recursive: true);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    private static ValueTask<int> FilledLength(Stream raw, byte[] chunk) =>
        raw.ReadAtLeastAsync(chunk, CHUNK_BYTES, throwOnEndOfStream: false);

    /// <summary>Upload that keeps each part in its own file.</summary>
    // A part gets its place once it is written whole. Completing renames the directory of the parts.
    private sealed class FileUpload(string openDirectory, string arrivingDirectory, string completeDirectory)
        : UploadEnvelope(
            () =>
            {
                Directory.CreateDirectory(openDirectory);
                Directory.CreateDirectory(arrivingDirectory);
                return Task.CompletedTask;
            },
            (part, raw) =>
                WritePart(
                    Path.Combine(arrivingDirectory, $"{Guid.NewGuid():N}"),
                    Path.Combine(openDirectory, $"{part}"),
                    raw
                ),
            () =>
                PartsUnlessCompletedMeanwhile(openDirectory, completeDirectory)
                    .ToAsyncEnumerable(),
            () =>
            {
                MoveUnlessMoved(openDirectory, completeDirectory);
                DeleteDirectory(arrivingDirectory);
                return Task.CompletedTask;
            }
        )
    {
        private static void MoveUnlessMoved(string openDirectory, string completeDirectory)
        {
            try
            {
                if (!Directory.Exists(completeDirectory))
                    Directory.Move(openDirectory, completeDirectory);
            }
            catch (IOException) when (Directory.Exists(completeDirectory))
            {
            }
        }

        private static async Task WritePart(string arrivingPath, string path, Stream raw)
        {
            try
            {
                await Write(arrivingPath, raw);
                System.IO.File.Move(arrivingPath, path, overwrite: true);
            }
            catch (IOException exception) when (exception is DirectoryNotFoundException or FileNotFoundException)
            {
                throw ClosedUploadException(path, exception);
            }
            catch
            {
                Delete(arrivingPath);
                throw;
            }
        }

        private static IReadOnlyCollection<ArrivedPart> PartsUnlessCompletedMeanwhile(string openDirectory, string completeDirectory)
        {
            IReadOnlyCollection<ArrivedPart> parts;
            try
            {
                parts = PartsIn(openDirectory);
            }
            catch (IOException exception) when (exception is DirectoryNotFoundException or FileNotFoundException)
            {
                parts = Directory.Exists(completeDirectory)
                    ? PartsIn(completeDirectory)
                    : throw ClosedUploadException(openDirectory, exception);
            }
            return parts;
        }

        private static IReadOnlyCollection<ArrivedPart> PartsIn(string directory) =>
            new DirectoryInfo(directory)
                .EnumerateFiles()
                .Select(part =>
                    new ArrivedPart(
                        int.Parse(part.Name),
                        part.Length
                    )
                ).ToList();

        private static InvalidOperationException ClosedUploadException(string path, Exception exception) =>
            new($"The upload to {path} takes no parts: it is complete, or a commit has replaced or aborted it.", exception);
    }
}
