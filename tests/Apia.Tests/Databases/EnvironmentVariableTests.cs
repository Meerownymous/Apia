using Apia.Test.Shared.Databases;
using Xunit;

namespace Apia.Tests.Databases;

public sealed class EnvironmentVariableTests
{
    [Fact]
    public void Text_AnswersTheValue_OfASetVariable()
    {
        var variable = $"APIA_{Guid.NewGuid():N}";
        Environment.SetEnvironmentVariable(variable, "set");

        Assert.Equal(
            "set",
            new EnvironmentVariable(variable)
                .Text()
        );
    }

    [Fact]
    public void Text_IsEmpty_ForAVariableNotSet() =>
        Assert.Empty(
            new EnvironmentVariable($"APIA_{Guid.NewGuid():N}")
                .Text()
        );
}
