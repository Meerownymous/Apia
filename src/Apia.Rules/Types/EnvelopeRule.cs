using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Apia.Rules.Types;

/// <summary>Reports a class that implements an interface by itself although the interface has an envelope.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class EnvelopeRule : DiagnosticAnalyzer
{
    private readonly DiagnosticDescriptor descriptor = new(
        "APIA1020",
        "A class wears the envelope of its interface",
        "'{0}' implements {1} by itself. Derive it from {2} and hand that a composed object or lambdas.",
        "Types",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true
    );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(descriptor);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(started =>
        {
            var classes = new AuthoredClasses(started.Compilation).ToImmutableArray();
            started.RegisterSymbolAction(named => Analyze(named, classes), SymbolKind.NamedType);
        });
    }

    private void Analyze(SymbolAnalysisContext context, ImmutableArray<INamedTypeSymbol> classes)
    {
        var type = (INamedTypeSymbol)context.Symbol;
        if (type.TypeKind is TypeKind.Class or TypeKind.Struct)
            foreach (var contract in type.Interfaces.Select(implemented => implemented.OriginalDefinition))
                foreach (var envelope in classes.Where(candidate => IsEnvelope(candidate, contract)).Take(1))
                    if (!IsEnvelope(type, contract) && !DoesGenericWork(type, contract, envelope, classes))
                        context.ReportDiagnostic(
                            Diagnostic.Create(descriptor, type.Locations[0], type.Name, contract.Name, envelope.Name)
                        );
    }

    /// <summary>Whether the class is the envelope of the interface: abstract and named for it.</summary>
    private static bool IsEnvelope(INamedTypeSymbol type, INamedTypeSymbol contract) =>
        type.IsAbstract && type.Name == $"{contract.Name.Substring(1)}Envelope" && Implements(type, contract);

    /// <summary>
    /// Whether the class answers a generic member, which no lambda states, and the interface has no other class for it.
    /// </summary>
    private static bool DoesGenericWork(
        INamedTypeSymbol type,
        INamedTypeSymbol contract,
        INamedTypeSymbol envelope,
        ImmutableArray<INamedTypeSymbol> classes
    )
    {
        var lambdaClasses = classes.Where(candidate => IsLambdaClass(candidate, contract, envelope))
            .ToList();
        return contract.GetMembers().OfType<IMethodSymbol>().Any(member => member.IsGenericMethod)
            && (
                lambdaClasses.Count > 0
                    ? lambdaClasses.Contains(type.OriginalDefinition, SymbolEqualityComparer.Default)
                    : !Parameters(type).Any(parameter => Gives(parameter.Type, contract))
            );
    }

    /// <summary>Whether the class stands beside the envelope and is made of lambdas alone.</summary>
    private static bool IsLambdaClass(INamedTypeSymbol type, INamedTypeSymbol contract, INamedTypeSymbol envelope) =>
        !type.IsAbstract
        && Implements(type, contract)
        && SymbolEqualityComparer.Default.Equals(type.ContainingSymbol, envelope.ContainingSymbol)
        && type.InstanceConstructors.All(constructor =>
            constructor.Parameters.Length > 0
            && constructor.Parameters.All(parameter =>
                parameter.Type.TypeKind == TypeKind.Delegate && !Gives(parameter.Type, contract)
            )
        );

    private static bool Implements(INamedTypeSymbol type, INamedTypeSymbol contract) =>
        type.Interfaces.Any(implemented =>
            SymbolEqualityComparer.Default.Equals(implemented.OriginalDefinition, contract)
        );

    private static IEnumerable<IParameterSymbol> Parameters(INamedTypeSymbol type) =>
        type.InstanceConstructors.SelectMany(constructor => constructor.Parameters);

    /// <summary>Whether the parameter is an object of the interface, or a function or a Lazy that gives one.</summary>
    private static bool Gives(ITypeSymbol parameter, INamedTypeSymbol contract) =>
        parameter is INamedTypeSymbol named
        && (
            SymbolEqualityComparer.Default.Equals(named.OriginalDefinition, contract)
            || named.Name == "Lazy" && Gives(named.TypeArguments[0], contract)
            || named.DelegateInvokeMethod is { } invoked && Gives(invoked.ReturnType, contract)
        );
}
