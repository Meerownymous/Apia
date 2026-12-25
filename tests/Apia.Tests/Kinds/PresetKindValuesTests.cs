using Apia.Kinds;
using Xunit;

namespace Apia.Tests.Kinds;

/// <summary>Tests of values for many kinds, one of which is given from the start.</summary>
public sealed class PresetKindValuesTests
{
    [Fact]
    public void Value_AnswersThePreset_ForItsKind() =>
        Assert.Equal(
            "preset",
            new PresetKindValues<string>("preset")
                .Value("made", static text => text)
        );

    [Fact]
    public void Value_MakesTheValue_ForAnotherKind() =>
        Assert.Equal(
            new Uri("https://apia.example/made"),
            new PresetKindValues<string>("preset")
                .Value("made", static text => new Uri($"https://apia.example/{text}"))
        );

    [Fact]
    public void Value_MakesTheValue_ForAKindThePresetConvertsTo() =>
        Assert.Equal(
            ["made"],
            new PresetKindValues<IEnumerable<string>>(["preset"])
                .Value<IEnumerable<object>, string>("made", static text => new[] { text })
        );

    [Fact]
    public void KeptValue_AnswersThePreset_ForItsKind() =>
        Assert.Equal(
            "preset",
            new PresetKindValues<string>("preset")
                .KeptValue<string>()
                .Match(kept => kept, _ => string.Empty)
        );

    [Fact]
    public void KeptValue_AnswersNone_ForAnotherKind() =>
        Assert.True(
            new PresetKindValues<string>("preset")
                .KeptValue<Uri>()
                .Match(_ => false, none => true)
        );

    [Fact]
    public void KeptValue_AnswersNone_ForAKindThePresetConvertsTo() =>
        Assert.True(
            new PresetKindValues<IEnumerable<string>>(["preset"])
                .KeptValue<IEnumerable<object>>()
                .Match(_ => false, none => true)
        );

    [Fact]
    public void KeptValue_AnswersThePreset_BesideManyOtherKinds()
    {
        var values = new PresetKindValues<string>("preset");
        values.Value(1, static number => number);
        values.Value(1, static number => (long)number);
        values.Value(1, static number => (short)number);
        values.Value(1, static number => (byte)number);
        values.Value(1, static number => (double)number);

        Assert.Equal(
            "preset",
            values.KeptValue<string>()
                .Match(kept => kept, _ => string.Empty)
        );
    }
}
