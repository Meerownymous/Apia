using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Apia.Rules.Types;

/// <summary>Reports an interface that declares more than five methods.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class InterfaceMethodCountRule : DiagnosticAnalyzer
{
    private const int MAX_METHODS = 5;

    private readonly DiagnosticDescriptor descriptor = new(
        "APIA1013",
        "An interface has at most five methods",
        "'{0}' declares {1} methods. An interface has one to five: split it along what its callers need, or join methods that answer one question.",
        "Types",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(descriptor);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSymbolAction(Analyze, SymbolKind.NamedType);
    }

    private void Analyze(SymbolAnalysisContext context)
    {
        var type = (INamedTypeSymbol)context.Symbol;
        var count = type.GetMembers()
            .OfType<IMethodSymbol>()
            .Count(method => method.MethodKind == MethodKind.Ordinary);
        if (type.TypeKind == TypeKind.Interface && count > MAX_METHODS)
            context.ReportDiagnostic(
                Diagnostic.Create(descriptor, type.Locations[0], type.Name, count)
            );
    }
}
