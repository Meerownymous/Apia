using Apia.Rules.Types;
using Microsoft.CodeAnalysis;
using Xunit;

namespace Apia.Rules.Tests.Types;

public sealed class OneOfMatchRuleTests
{
    [Theory]
    [InlineData("public class Answer { public bool Is(OneOf.OneOf<int, string> answer) => answer.IsT0; }")]
    [InlineData("public class Answer { public int Read(OneOf.OneOf<int, string> answer) => answer.AsT0; }")]
    [InlineData("public class Answer { public bool Picks(OneOf.OneOf<int, string> answer) => answer.TryPickT0(out var number, out var text); }")]
    [InlineData("public class Answer { public bool Is(OneOf.OneOf<int, string> answer) => answer is { IsT0: true }; }")]
    [InlineData("public record Found(int Id) : OneOf.OneOfBase<int, string>(Id); public class Answer { public bool Is(Found found) => found.IsT1; }")]
    public void Rule_ReportsAReadByPosition(string snippet) =>
        Assert.Contains(
            "APIA1017",
            new ReportedIds(new OneOfMatchRule(), snippet)
        );

    [Fact]
    public void Rule_PassesAMatch() =>
        Assert.Empty(
            new ReportedIds(
                new OneOfMatchRule(),
                "public class Answer { public bool Is(OneOf.OneOf<int, string> answer) => answer.Match(number => true, _ => false); }"
            )
        );

    [Fact]
    public void Rule_PassesTheValueOfAnAnswer() =>
        Assert.Empty(
            new ReportedIds(
                new OneOfMatchRule(),
                "public class Answer { public object Read(OneOf.OneOf<int, string> answer) => answer.Value; }"
            )
        );

    [Fact]
    public void Rule_PassesAMemberOfAnotherTypeThatSharesTheName() =>
        Assert.Empty(
            new ReportedIds(
                new OneOfMatchRule(),
                "public class Pair { public bool IsT0 => true; } public class Answer { public bool Is(Pair pair) => pair.IsT0; }"
            )
        );

    [Fact]
    public void Rule_Fails() =>
        Assert.Equal(
            DiagnosticSeverity.Error,
            new OneOfMatchRule().SupportedDiagnostics[0].DefaultSeverity
        );
}
