using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Apia.Rules.Types;

/// <summary>
/// Reports a type or member that is internal or protected, an accessor included. A top-level type without a modifier is
/// internal. A member that redeclares an inherited one passes, since it repeats that member's accessibility, and so does
/// a primary constructor, whose accessibility the language sets.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class AccessibilityRule : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor DESCRIPTOR = new(
        "APIA1007",
        "A type or member is public or private",
        "'{0}' is {1}. Types and members are public or private: make a type public, and give a member that reaches across classes an interface of its own.",
        "Types",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(DESCRIPTOR);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSymbolAction(
            Analyze,
            SymbolKind.NamedType,
            SymbolKind.Method,
            SymbolKind.Property,
            SymbolKind.Field,
            SymbolKind.Event
        );
    }

    private static void Analyze(SymbolAnalysisContext context)
    {
        var symbol = context.Symbol;
        if (IsAuthored(symbol) && Hidden(symbol) is var hidden && hidden != Accessibility.NotApplicable)
            context.ReportDiagnostic(
                Diagnostic.Create(
                    DESCRIPTOR,
                    symbol.Locations[0],
                    symbol.Name,
                    Keyword(hidden)
                )
            );
    }

    private static bool IsAuthored(ISymbol symbol) =>
        !symbol.IsImplicitlyDeclared &&
        !symbol.IsOverride &&
        !IsPrimaryConstructor(symbol) &&
        symbol is not IMethodSymbol { AssociatedSymbol: not null };

    /// <summary>Whether the symbol is a constructor declared in the head of its type, where an abstract class makes it protected.</summary>
    private static bool IsPrimaryConstructor(ISymbol symbol) =>
        symbol is IMethodSymbol { MethodKind: MethodKind.Constructor } constructor
            && constructor.DeclaringSyntaxReferences.Any(reference => reference.GetSyntax() is TypeDeclarationSyntax);

    /// <summary>The first internal or protected accessibility of the symbol and its accessors, NotApplicable where none is.</summary>
    private static Accessibility Hidden(ISymbol symbol) =>
        IsHidden(symbol.DeclaredAccessibility)
            ? symbol.DeclaredAccessibility
            : symbol is IPropertySymbol property
                ? HiddenAccessor(property)
                : Accessibility.NotApplicable;

    private static Accessibility HiddenAccessor(IPropertySymbol property) =>
        property.GetMethod is { } getter && IsHidden(getter.DeclaredAccessibility)
            ? getter.DeclaredAccessibility
            : property.SetMethod is { } setter && IsHidden(setter.DeclaredAccessibility)
                ? setter.DeclaredAccessibility
                : Accessibility.NotApplicable;

    private static bool IsHidden(Accessibility accessibility) =>
        accessibility is Accessibility.Internal
            or Accessibility.Protected
            or Accessibility.ProtectedOrInternal
            or Accessibility.ProtectedAndInternal;

    private static string Keyword(Accessibility accessibility) =>
        accessibility switch
        {
            Accessibility.Internal => "internal",
            Accessibility.Protected => "protected",
            Accessibility.ProtectedOrInternal => "protected internal",
            _ => "private protected"
        };
}
