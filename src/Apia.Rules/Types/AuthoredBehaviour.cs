using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Apia.Rules.Types;

/// <summary>
/// The members of a type that its author gave behaviour: methods, operators and properties with a body.
/// </summary>
public sealed class AuthoredBehaviour(INamedTypeSymbol type) : IEnumerable<ISymbol>
{
    public IEnumerator<ISymbol> GetEnumerator() =>
        type.GetMembers()
            .Where(Behaves)
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private static bool Behaves(ISymbol member) =>
        member switch
        {
            IMethodSymbol method => method.MethodKind is MethodKind.Ordinary or MethodKind.UserDefinedOperator or
                                        MethodKind.Conversion or MethodKind.ExplicitInterfaceImplementation &&
                                    !method.IsImplicitlyDeclared,
            IPropertySymbol property => property.DeclaringSyntaxReferences
                .Select(reference => reference.GetSyntax())
                .OfType<PropertyDeclarationSyntax>()
                .Any(HasBody),
            _ => false
        };

    private static bool HasBody(PropertyDeclarationSyntax property) =>
        property.ExpressionBody is not null ||
        property.AccessorList is { } accessors &&
        accessors.Accessors.Any(accessor => accessor.Body is not null || accessor.ExpressionBody is not null);
}
