using System.Collections;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;

namespace Apia.Rules.Types;

/// <summary>A type followed by each of its base classes, nearest first.</summary>
public sealed class Lineage(INamedTypeSymbol type) : IEnumerable<INamedTypeSymbol>
{
    public IEnumerator<INamedTypeSymbol> GetEnumerator()
    {
        for (INamedTypeSymbol? ancestor = type; ancestor is not null; ancestor = ancestor.BaseType)
            yield return ancestor;
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
