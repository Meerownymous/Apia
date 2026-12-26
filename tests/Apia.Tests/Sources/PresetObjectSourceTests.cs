using Apia.Sources;
using Xunit;

namespace Apia.Tests.Sources;

public sealed class PresetObjectSourceTests
{
    [Fact]
    public void Object_AnswersThePreset_ForItsType() =>
        Assert.Equal(
            "preset",
            new PresetObjectSource<string>("preset")
                .Object("made", static text => text)
        );

    [Fact]
    public void Object_MakesTheObject_ForAnotherType() =>
        Assert.Equal(
            new Uri("https://apia.example/made"),
            new PresetObjectSource<string>("preset")
                .Object("made", static text => new Uri($"https://apia.example/{text}"))
        );

    [Fact]
    public void Object_MakesTheObject_ForATypeThePresetConvertsTo() =>
        Assert.Equal(
            ["made"],
            new PresetObjectSource<IEnumerable<string>>(["preset"])
                .Object<IEnumerable<object>, string>("made", static text => new[] { text })
        );

    [Fact]
    public void Object_AnswersThePreset_WithoutAState() =>
        Assert.Equal(
            "preset",
            new PresetObjectSource<string>("preset")
                .Object<string>()
                .Match(kept => kept, _ => string.Empty)
        );

    [Fact]
    public void Object_AnswersNone_ForAnotherType() =>
        Assert.True(
            new PresetObjectSource<string>("preset")
                .Object<Uri>()
                .Match(_ => false, none => true)
        );

    [Fact]
    public void Object_AnswersNone_ForATypeThePresetConvertsTo() =>
        Assert.True(
            new PresetObjectSource<IEnumerable<string>>(["preset"])
                .Object<IEnumerable<object>>()
                .Match(_ => false, none => true)
        );

    [Fact]
    public void Object_AnswersThePreset_BesideManyOtherTypes()
    {
        var source = new PresetObjectSource<string>("preset");
        source.Object(1, static number => number);
        source.Object(1, static number => (long)number);
        source.Object(1, static number => (short)number);
        source.Object(1, static number => (byte)number);
        source.Object(1, static number => (double)number);

        Assert.Equal(
            "preset",
            source.Object<string>()
                .Match(kept => kept, _ => string.Empty)
        );
    }
}
