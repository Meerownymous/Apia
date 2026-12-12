using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Apia.Rules.Layout;

/// <summary>Each token under this node that begins a step and shares its line with what stands before it.</summary>
public sealed class CrowdedTokens(SyntaxNode root) : IEnumerable<SyntaxToken>
{
    public IEnumerator<SyntaxToken> GetEnumerator() =>
        root.DescendantNodesAndSelf(node => !IsOneLine(node))
            .SelectMany(Starts)
            .Where(token => !BeginsLine(token))
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Whether the node is written as one piece, whatever it calls.</summary>
    private static bool IsOneLine(SyntaxNode node) =>
        node is InterpolatedStringExpressionSyntax or AttributeListSyntax;

    /// <summary>The tokens the node wants at the beginning of a line.</summary>
    private static IEnumerable<SyntaxToken> Starts(SyntaxNode node) =>
        node switch
        {
            ArgumentListSyntax list => Items(
                list.Arguments.Select(argument => (SyntaxNode)argument)
                    .ToList()
            ),
            CollectionExpressionSyntax collection => Items(
                collection.Elements.Select(item => (SyntaxNode)item)
                    .ToList()
            ),
            LambdaExpressionSyntax { ExpressionBody: { } body } => Body(body),
            ArrowExpressionClauseSyntax arrow => Body(arrow.Expression),
            ForEachStatementSyntax loop => Body(loop.Expression),
            ForEachVariableStatementSyntax loop => Body(loop.Expression),
            ExpressionSyntax end => LaterCalls(end),
            _ => Enumerable.Empty<SyntaxToken>()
        };

    /// <summary>Every item of a list that holds a step, apart from a lambda that is alone in it.</summary>
    private static IEnumerable<SyntaxToken> Items(IReadOnlyList<SyntaxNode> items) =>
        items.Any(item => Depth(item) > 0) && !IsLoneLambda(items)
            ? items.Select(item => item.GetFirstToken())
            : Enumerable.Empty<SyntaxToken>();

    private static bool IsLoneLambda(IReadOnlyList<SyntaxNode> items) =>
        items.Count == 1 && items[0] is ArgumentSyntax { Expression: LambdaExpressionSyntax };

    /// <summary>The start of a body that holds more than one step, behind its await where it has one.</summary>
    private static IEnumerable<SyntaxToken> Body(ExpressionSyntax body) =>
        Depth(body) > 1 || Steps(body) > 1
            ? new[] { Awaited(body) }
            : Enumerable.Empty<SyntaxToken>();

    private static SyntaxToken Awaited(ExpressionSyntax body) =>
        body is AwaitExpressionSyntax wait && BeginsLine(wait.Expression.GetFirstToken())
            ? wait.Expression.GetFirstToken()
            : body.GetFirstToken();

    /// <summary>The "." of every call behind the first step of the chain that follows no closing line.</summary>
    private static IEnumerable<SyntaxToken> LaterCalls(ExpressionSyntax end) =>
        new ChainLinks(end)
            .Where(link => link.IsLaterCall && !IsPlain(link.Start) && !link.Dot.FollowsClosingLine())
            .Select(link => link.Dot);

    /// <summary>Whether the chain starts at something written down, which is no step of its own.</summary>
    private static bool IsPlain(SyntaxToken start) =>
        start.Parent is LiteralExpressionSyntax or TypeOfExpressionSyntax or DefaultExpressionSyntax ||
        start.Parent is InterpolatedStringExpressionSyntax ||
        start.Parent is ParenthesizedExpressionSyntax group && Depth(group) == 0 && Steps(group.Expression) == 0;

    /// <summary>How many calls and constructions the chain ending here takes, one after the other.</summary>
    private static int Steps(ExpressionSyntax end) =>
        end switch
        {
            AwaitExpressionSyntax wait => Steps(wait.Expression),
            ParenthesizedExpressionSyntax group => Steps(group.Expression),
            PostfixUnaryExpressionSyntax postfix => Steps(postfix.Operand),
            InvocationExpressionSyntax call when IsNameOf(call) => 0,
            InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax access } => Steps(access.Expression) + 1,
            InvocationExpressionSyntax => 1,
            BaseObjectCreationExpressionSyntax => 1,
            MemberAccessExpressionSyntax access => Steps(access.Expression),
            ElementAccessExpressionSyntax element => Steps(element.Expression),
            _ => 0
        };

    /// <summary>
    /// How deep steps with arguments stand inside each other: a lambda takes one level off its body, and a target-typed
    /// construction is a value.
    /// </summary>
    private static int Depth(SyntaxNode node) =>
        node switch
        {
            InterpolatedStringExpressionSyntax => 0,
            LambdaExpressionSyntax lambda => System.Math.Max(
                0,
                Within(lambda) - 1
            ),
            ImplicitObjectCreationExpressionSyntax creation => Within(creation),
            ObjectCreationExpressionSyntax creation => System.Math.Max(
                Held(creation.ArgumentList),
                creation.Initializer is { } initializer ? Within(initializer) : 0
            ),
            InvocationExpressionSyntax call when IsNameOf(call) => 0,
            InvocationExpressionSyntax call => System.Math.Max(
                System.Math.Max(
                    Held(call.ArgumentList),
                    Depth(call.Expression)
                ),
                Steps(call) > 1 ? 1 : 0
            ),
            _ => Within(node)
        };

    /// <summary>The depth of a step with these arguments: none where it takes none.</summary>
    private static int Held(ArgumentListSyntax? list) =>
        list is { Arguments.Count: > 0 }
            ? 1 + list.Arguments.Max(argument => Depth(argument))
            : 0;

    private static int Within(SyntaxNode node) =>
        node.ChildNodes()
            .Select(Depth)
            .DefaultIfEmpty(0)
            .Max();

    private static bool IsNameOf(InvocationExpressionSyntax call) =>
        call.Expression is IdentifierNameSyntax { Identifier.ValueText: "nameof" };

    private static bool BeginsLine(SyntaxToken token) =>
        string.IsNullOrWhiteSpace(
            token.SyntaxTree!.GetText()
                .Lines
                .GetLineFromPosition(token.SpanStart)
                .ToString()
                .Substring(
                    0,
                    token.SyntaxTree.GetLineSpan(token.Span).StartLinePosition.Character
                )
        );
}
