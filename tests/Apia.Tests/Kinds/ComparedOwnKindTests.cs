using Apia.Kinds;
using OneOf;
using Xunit;

namespace Apia.Tests.Kinds;

/// <summary>The own kind, which answers its value as the kind asked where the two are the same.</summary>
public sealed class ComparedOwnKindTests
{
    [Fact]
    public void Value_AnswersTheOwnValue_ForTheOwnKind() =>
        Assert.Equal(
            "own",
            new ComparedOwnKind<string>()
                .Value("own", static text => text, static _ => "other")
        );

    [Fact]
    public void Value_AnswersTheOtherValue_ForAnotherKind() =>
        Assert.Equal(
            new Uri("https://apia.example/other"),
            new ComparedOwnKind<string>()
                .Value(
                    "other",
                    static text => text,
                    static text => new Uri($"https://apia.example/{text}")
                )
        );

    [Fact]
    public void Value_AnswersTheOtherValue_ForAKindTheOwnOneConvertsTo() =>
        Assert.Empty(
            new ComparedOwnKind<IEnumerable<string>>()
                .Value<IEnumerable<object>, string>(
                    "own",
                    static text => [text],
                    static _ => []
                )
        );

    [Fact]
    public void Answer_AnswersTheOwnValue_ForTheOwnKind() =>
        Assert.Equal(
            "own",
            new ComparedOwnKind<string>()
                .Answer<string, string>(
                    "own",
                    static text => text,
                    static _ => new None(typeof(string))
                ).Match(text => text, _ => "none")
        );

    [Fact]
    public void Answer_AnswersTheOtherAnswer_ForAnotherKind() =>
        Assert.Equal(
            typeof(Uri),
            new ComparedOwnKind<string>()
                .Answer<Uri, string>(
                    "own",
                    static text => text,
                    static _ => new None(typeof(Uri))
                ).Match(_ => typeof(string), none => none.Sought)
        );
}
