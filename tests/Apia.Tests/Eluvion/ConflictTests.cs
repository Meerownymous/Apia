using System.Text.Json;
using Apia.Eluvion;
using Xunit;

namespace Apia.Tests.Eluvion;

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
