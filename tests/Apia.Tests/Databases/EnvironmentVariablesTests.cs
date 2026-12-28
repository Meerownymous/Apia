using Apia.Test.Shared.Databases;
using Xunit;

namespace Apia.Tests.Databases;

public sealed class EnvironmentVariablesTests
{
    [Fact]
    public void TryGetValue_AnswersTheText_OfASetVariable()
    {
        var variable = $"APIA_{Guid.NewGuid():N}";
        Environment.SetEnvironmentVariable(variable, "set");
        new EnvironmentVariables()
            .TryGetValue(variable, out var text);

        Assert.Equal("set", text);
    }

    [Fact]
    public void TryGetValue_FindsAVariable_SetAfterTheVariablesWereMade()
    {
        var variables = new EnvironmentVariables();
        var variable = $"APIA_{Guid.NewGuid():N}";
        var foundBefore = variables.TryGetValue(variable, out _);
        Environment.SetEnvironmentVariable(variable, "set");

        Assert.Equal(
            (false, true),
            (foundBefore, variables.TryGetValue(variable, out _))
        );
    }

    [Fact]
    public void TryGetValue_FindsNothing_ForAVariableNotSet() =>
        Assert.False(
            new EnvironmentVariables()
                .TryGetValue($"APIA_{Guid.NewGuid():N}", out _)
        );

    [Fact]
    public void GetValueOrDefault_IsEmpty_ForAVariableNotSet() =>
        Assert.Empty(
            new EnvironmentVariables()
                .GetValueOrDefault($"APIA_{Guid.NewGuid():N}", "")
        );

    [Fact]
    public void ContainsKey_Holds_ForASetVariable()
    {
        var variable = $"APIA_{Guid.NewGuid():N}";
        Environment.SetEnvironmentVariable(variable, "set");

        Assert.True(
            new EnvironmentVariables()
                .ContainsKey(variable)
        );
    }

    [Fact]
    public void Indexer_AnswersTheText_OfASetVariable()
    {
        var variable = $"APIA_{Guid.NewGuid():N}";
        Environment.SetEnvironmentVariable(variable, "set");

        Assert.Equal(
            "set",
            new EnvironmentVariables()[variable]
        );
    }

    [Fact]
    public void Indexer_Throws_ForAVariableNotSet() =>
        Assert.Throws<KeyNotFoundException>(() =>
            new EnvironmentVariables()[$"APIA_{Guid.NewGuid():N}"]
        );

    [Fact]
    public void Enumeration_HoldsASetVariable()
    {
        var variable = $"APIA_{Guid.NewGuid():N}";
        Environment.SetEnvironmentVariable(variable, "set");

        Assert.Contains(
            new KeyValuePair<string, string>(variable, "set"),
            new EnvironmentVariables()
        );
    }

    [Fact]
    public void Keys_HoldASetVariable()
    {
        var variable = $"APIA_{Guid.NewGuid():N}";
        Environment.SetEnvironmentVariable(variable, "set");

        Assert.Contains(
            variable,
            new EnvironmentVariables()
                .Keys
        );
    }

    [Fact]
    public void Values_HoldTheTextOfASetVariable()
    {
        var text = $"set {Guid.NewGuid():N}";
        Environment.SetEnvironmentVariable($"APIA_{Guid.NewGuid():N}", text);

        Assert.Contains(
            text,
            new EnvironmentVariables()
                .Values
        );
    }

    [Fact]
    public void Count_CountsASetVariable()
    {
        Environment.SetEnvironmentVariable($"APIA_{Guid.NewGuid():N}", "set");

        Assert.InRange(
            new EnvironmentVariables()
                .Count,
            1,
            int.MaxValue
        );
    }
}
