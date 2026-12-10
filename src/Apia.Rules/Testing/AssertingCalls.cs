using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Apia.Rules.Testing;

/// <summary>
/// The calls within a syntax node that assert: a member of xunit's Assert, a Verify method of the Roslyn testing
/// packages, and a call of a method declared in source whose body asserts, each helper call counting once. An
/// assertion whose value another assertion compares, such as the exception that Assert.Throws catches, leads up to
/// that comparison and does not count.
/// </summary>
public sealed class AssertingCalls(Compilation compilation, SyntaxNode body) : IEnumerable<InvocationExpressionSyntax>
{
    public IEnumerator<InvocationExpressionSyntax> GetEnumerator() =>
        Within(body, ImmutableHashSet<IMethodSymbol>.Empty)
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private IEnumerable<InvocationExpressionSyntax> Within(SyntaxNode node, ImmutableHashSet<IMethodSymbol> visited) =>
        node.DescendantNodes()
            .OfType<InvocationExpressionSyntax>()
            .Where(call => Asserts(call, visited) && !LeadsUpToAssertion(call));

    private bool Asserts(InvocationExpressionSyntax call, ImmutableHashSet<IMethodSymbol> visited) =>
        compilation.GetSemanticModel(call.SyntaxTree)
            .GetSymbolInfo(call)
            .Symbol is IMethodSymbol method &&
        (IsAssertion(method) || !visited.Contains(method) && AssertsWithin(method, visited.Add(method)));

    /// <summary>Whether the call hands a value to an assertion that holds it, within the same statement.</summary>
    private bool LeadsUpToAssertion(InvocationExpressionSyntax call) =>
        compilation.GetSemanticModel(call.SyntaxTree)
            .GetSymbolInfo(call)
            .Symbol is IMethodSymbol { ReturnsVoid: false } method &&
        IsAssertion(method) &&
        call.Ancestors()
            .TakeWhile(ancestor => ancestor is not (StatementSyntax or AnonymousFunctionExpressionSyntax))
            .OfType<InvocationExpressionSyntax>()
            .Any(outer =>
                compilation.GetSemanticModel(outer.SyntaxTree)
                    .GetSymbolInfo(outer)
                    .Symbol is IMethodSymbol asserting && IsAssertion(asserting)
            );

    /// <summary>Whether the method is declared in source, and its body asserts.</summary>
    private bool AssertsWithin(IMethodSymbol method, ImmutableHashSet<IMethodSymbol> visited) =>
        method.DeclaringSyntaxReferences
            .Select(reference => reference.GetSyntax())
            .Any(declaration =>
                Within(declaration, visited)
                    .Any()
            );

    private static bool IsAssertion(IMethodSymbol method) =>
        method.ContainingType.ToDisplayString() == "Xunit.Assert" ||
        method.Name.StartsWith("Verify", System.StringComparison.Ordinal) && IsOfRoslynTesting(method.ContainingNamespace);

    private static bool IsOfRoslynTesting(INamespaceSymbol space) =>
        space.ToDisplayString()
            .StartsWith("Microsoft.CodeAnalysis.", System.StringComparison.Ordinal) &&
        space.ToDisplayString()
            .EndsWith(".Testing", System.StringComparison.Ordinal);
}
