using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace Apia.Rules.Types;

/// <summary>
/// The interfaces of a type that its author chose, leaving out the equality the compiler gives a record.
/// </summary>
public sealed class ChosenInterfaces(INamedTypeSymbol type, IEnumerable<INamedTypeSymbol> interfaces)
    : IEnumerable<INamedTypeSymbol>
{
    public IEnumerator<INamedTypeSymbol> GetEnumerator() =>
        interfaces.Where(contract => !type.IsRecord || !IsOwnEquality(contract))
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>
    /// Whether the interface is the equality the compiler gives the record or one of its base records.
    /// </summary>
    private bool IsOwnEquality(INamedTypeSymbol contract) =>
        contract.Name == "IEquatable" &&
        contract.ContainingNamespace.ToDisplayString() == "System" &&
        IsRecordInLineage(contract.TypeArguments[0]);

    private bool IsRecordInLineage(ITypeSymbol other) =>
        new Lineage(type)
            .Any(ancestor => ancestor.IsRecord && SymbolEqualityComparer.Default.Equals(ancestor, other));
}
