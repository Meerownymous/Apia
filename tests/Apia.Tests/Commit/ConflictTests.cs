using System.Text.Json;
using Apia.Memory.Branch.Commit;
using Xunit;

namespace Apia.Tests.Commit;

public sealed class ConflictTests
{
    [Fact]
    public void Conflict_NamesNothingThatChanged()
    {
        Assert.Equal(
            "{}",
            JsonSerializer.Serialize(new Conflict())
        );
    }
}
