using System.Security.Cryptography;
using System.Text;
using Apia.File;

namespace Apia.Tests.File;

/// <summary>A commit log whose one frame holds the given line, whatever the line says.</summary>
public sealed class OneFrameCommitLog : CommitLogEnvelope
{
    /// <summary>The commit log of the directory, whose one frame holds the line.</summary>
    public OneFrameCommitLog(string directory, string line)
        : this(
            new Lazy<ICommitLog>(() => Written(directory, line))
        )
    {
    }

    private OneFrameCommitLog(Lazy<ICommitLog> inner)
        : base(
            () => inner.Value.State(),
            (basis, changes, waitingSteps) => inner.Value.Append(basis, changes, waitingSteps),
            () => inner.Value.Flush(),
            (basis, sequence) => inner.Value.Successor(basis, sequence)
        )
    {
    }

    /// <summary>The commit log of the directory, with its file.</summary>
    private static ICommitLog Written(string directory, string line)
    {
        var frame = $"H {1:D19} {Encoding.UTF8.GetByteCount(line) + 1:D19}\n{line}\n";
        var checksum = Convert.ToHexString(
            SHA256.HashData(
                Encoding.UTF8.GetBytes(frame)
            ).AsSpan(0, 16)
        );
        Directory.CreateDirectory(directory);
        System.IO.File.WriteAllText(
            Path.Combine(directory, ".apia.1.log"),
            $"{0:D19}\n{frame}{checksum}\n"
        );
        return new FileCommitLog(directory);
    }
}
