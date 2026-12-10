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
/// that comparison and does not count, and neither does one inside Assert.All or Assert.Collection, which assert once
/// for each element.
/// </summary>
public sealed class AssertingCalls(Compilation compilation, SyntaxNode body) : IEnumerable<InvocationExpressionSyntax>
{
    public IEnumerator<InvocationExpressionSyntax> GetEnumerator() =>
        Within(body, ImmutableHashSet<IMethodSymbol>.Empty)
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private IEnumerable<InvocationExpressionSyntax> Within(SyntaxNode node, ImmutableHashSet<IMethodSymbol> visitedMethods) =>
        node.DescendantNodes()
            .OfType<InvocationExpressionSyntax>()
            .Where(call => Asserts(call, visitedMethods) && !LeadsUpToAssertion(call) && !IsWithinCollectionAssertion(call));

    private bool Asserts(InvocationExpressionSyntax call, ImmutableHashSet<IMethodSymbol> visitedMethods) =>
        Called(call)
            .Any(method => IsAssertion(method) || !visitedMethods.Contains(method) && AssertsWithin(method, visitedMethods.Add(method)));

    /// <summary>The method the call invokes, none where the compiler found no single one.</summary>
    private IEnumerable<IMethodSymbol> Called(InvocationExpressionSyntax call) =>
        new[]
        {
            compilation.GetSemanticModel(call.SyntaxTree)
                .GetSymbolInfo(call)
                .Symbol
        }
            .OfType<IMethodSymbol>();

    /// <summary>Whether the call stands in the lambda of Assert.All or Assert.Collection, which state their assertion for each element.</summary>
    private bool IsWithinCollectionAssertion(InvocationExpressionSyntax call) =>
        call.Ancestors()
            .OfType<InvocationExpressionSyntax>()
            .Any(outer =>
                Called(outer)
                    .Any(method => method.ContainingType.ToDisplayString() == "Xunit.Assert" && method.Name is "All" or "Collection")
            );

    /// <summary>Whether the call hands a value to an assertion that holds it, within the same statement.</summary>
    private bool LeadsUpToAssertion(InvocationExpressionSyntax call) =>
        Called(call)
            .Any(method => !method.ReturnsVoid && IsAssertion(method)) &&
        call.Ancestors()
            .TakeWhile(ancestor => ancestor is not (StatementSyntax or AnonymousFunctionExpressionSyntax))
            .OfType<InvocationExpressionSyntax>()
            .Any(outer =>
                Called(outer)
                    .Any(IsAssertion)
            );

    /// <summary>Whether the method is declared in source, and its body asserts.</summary>
    private bool AssertsWithin(IMethodSymbol method, ImmutableHashSet<IMethodSymbol> visitedMethods) =>
        method.DeclaringSyntaxReferences
            .Select(reference => reference.GetSyntax())
            .Any(declaration =>
                Within(declaration, visitedMethods)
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
