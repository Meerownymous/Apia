using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace Apia.Rules.Layout;

/// <summary>Where a token stands among the lines of its file.</summary>
public static class TokenSmarts
{
    /// <summary>
    /// Whether the token before this one is a closing sign on a closing line: nothing but closing signs stands before it
    /// there.
    /// </summary>
    public static bool FollowsClosingLine(this SyntaxToken token) =>
        IsClosingSign(
            token.GetPreviousToken()
        ) &&
        Lead(
            token.GetPreviousToken()
        )
            .TrimStart()
            .All(sign => sign is '}' or ']' or ')');

    private static bool IsClosingSign(SyntaxToken token) =>
        token.IsKind(SyntaxKind.CloseParenToken) ||
        token.IsKind(SyntaxKind.CloseBracketToken) ||
        token.IsKind(SyntaxKind.CloseBraceToken);

    /// <summary>What stands before the token on its line.</summary>
    private static string Lead(SyntaxToken token) =>
        token.SyntaxTree!.GetText()
            .ToString(
                TextSpan.FromBounds(
                    token.SyntaxTree.GetText()
                        .Lines
                        .GetLineFromPosition(token.SpanStart)
                        .Start,
                    token.SpanStart
                )
            );
}
