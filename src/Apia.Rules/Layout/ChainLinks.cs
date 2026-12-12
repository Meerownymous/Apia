using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Apia.Rules.Layout;

/// <summary>
/// Each "." of the fluent chain ending in this expression, from its start on, with the token the chain starts at and
/// whether it leads to a call behind the first; none where the expression is a part of a longer chain.
/// </summary>
public sealed class ChainLinks(ExpressionSyntax end) : IEnumerable<(SyntaxToken Dot, SyntaxToken Start, bool IsLaterCall)>
{
    public IEnumerator<(SyntaxToken Dot, SyntaxToken Start, bool IsLaterCall)> GetEnumerator() =>
        Links()
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private IEnumerable<(SyntaxToken Dot, SyntaxToken Start, bool IsLaterCall)> Links() =>
        IsPart(end) || !IsStep(end)
            ? Enumerable.Empty<(SyntaxToken Dot, SyntaxToken Start, bool IsLaterCall)>()
            : Linked(
                Parts(end)
                    .Reverse()
                    .ToList()
            );

    /// <summary>The links of the parts, the first of which is the start of the chain.</summary>
    private static IEnumerable<(SyntaxToken Dot, SyntaxToken Start, bool IsLaterCall)> Linked(IReadOnlyList<ExpressionSyntax> parts)
    {
        var start = parts[0].GetFirstToken();
        var called = !IsName(parts[0]);
        foreach (var access in parts.OfType<MemberAccessExpressionSyntax>())
        {
            yield return (access.OperatorToken, start, called && IsCall(access));
            called |= IsCall(access);
        }
    }

    /// <summary>The expression and each one it is built on, down to the start of the chain.</summary>
    private static IEnumerable<ExpressionSyntax> Parts(ExpressionSyntax part) =>
        IsStep(part)
            ? Parts(
                Under(part)
            )
                .Prepend(part)
            : [part];

    /// <summary>Whether the start only names something, so that the first call joins it on its line.</summary>
    private static bool IsName(ExpressionSyntax start) =>
        start is SimpleNameSyntax or InstanceExpressionSyntax or PredefinedTypeSyntax or AliasQualifiedNameSyntax &&
        start.Parent is not InvocationExpressionSyntax;

    private static bool IsPart(ExpressionSyntax part) =>
        part.Parent is ExpressionSyntax whole && IsStep(whole) && Under(whole) == part;

    private static bool IsStep(ExpressionSyntax part) =>
        part is InvocationExpressionSyntax or MemberAccessExpressionSyntax or ElementAccessExpressionSyntax ||
        part.IsKind(SyntaxKind.SuppressNullableWarningExpression);

    private static ExpressionSyntax Under(ExpressionSyntax step) =>
        step switch
        {
            InvocationExpressionSyntax call => call.Expression,
            MemberAccessExpressionSyntax access => access.Expression,
            ElementAccessExpressionSyntax element => element.Expression,
            _ => ((PostfixUnaryExpressionSyntax)step).Operand
        };

    private static bool IsCall(MemberAccessExpressionSyntax access) =>
        access.Parent is InvocationExpressionSyntax call && call.Expression == access;
}
