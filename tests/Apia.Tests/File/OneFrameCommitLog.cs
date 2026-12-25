using System.Security.Cryptography;
using System.Text;
using Apia.File;

namespace Apia.Tests.File;

/// <summary>A commit log with one frame, which has the given line even if the line is wrong.</summary>
public sealed class OneFrameCommitLog : CommitLogEnvelope
{
    /// <summary>The commit log of this directory, with one frame that has this line.</summary>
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

    /// <summary>The commit log of this directory, once its file is written.</summary>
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
