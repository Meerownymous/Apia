using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace Apia.Rules.Types;

/// <summary>The classes of the code outside any other type: those of packages and of the SDK are left out.</summary>
public sealed class AuthoredClasses(Compilation compilation) : IEnumerable<INamedTypeSymbol>
{
    public IEnumerator<INamedTypeSymbol> GetEnumerator() =>
        compilation.SourceModule.ReferencedAssemblySymbols.Append(compilation.Assembly)
            .Where(assembly => assembly.IsOfTheCode(compilation))
            .SelectMany(assembly => Classes(assembly.GlobalNamespace))
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private static IEnumerable<INamedTypeSymbol> Classes(INamespaceSymbol space) =>
        space.GetTypeMembers()
            .Where(type => type.TypeKind == TypeKind.Class)
            .Concat(
                space.GetNamespaceMembers()
                    .SelectMany(Classes)
            );
}
