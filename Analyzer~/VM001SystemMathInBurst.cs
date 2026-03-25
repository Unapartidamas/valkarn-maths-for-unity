using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace UnaPartidaMas.Valkarn.Mathematics.Analyzer
{
    /// <summary>
    /// VM001 — Detects calls to System.Math transcendental functions inside methods or types
    /// marked [BurstCompile] or implementing IJob / IJobParallelFor.
    ///
    /// IEEE 754-2008/2019 Section 5.3.1 mandates that sqrt() is correctly-rounded (round to
    /// nearest, ties to even), making it deterministic across all compliant platforms (x64,
    /// ARM64, WASM). Sqrt is therefore NOT flagged.
    ///
    /// The remaining transcendentals (sin, cos, tan, asin, acos, atan, atan2, pow, log, exp)
    /// are NOT required to be correctly-rounded by IEEE 754 — they route to platform-native
    /// libm and produce different bit results on x64, ARM64, and WASM, breaking cross-platform
    /// determinism. Replace with fpmath equivalents where available.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class VM001SystemMathInBurstAnalyzer : DiagnosticAnalyzer
    {
        public const string DiagnosticId = "VM001";

        // Two descriptors: one for methods that have an fpmath replacement, one for those that don't.
        private static readonly DiagnosticDescriptor RuleWithReplacement = new DiagnosticDescriptor(
            id:                 DiagnosticId,
            title:              "System.Math transcendental used in Burst context",
            messageFormat:      "'{0}' routes to platform-native libm and breaks cross-platform determinism. Use fpmath.{1}() instead.",
            category:           "Determinism",
            defaultSeverity:    DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description:        "System.Math.Sin/Cos/Tan/Atan/Atan2/Asin/Acos/Pow/Log/Exp produce platform-dependent " +
                                "results (different on x64, ARM64, WASM). Inside [BurstCompile] contexts, " +
                                "use Valkarn Mathematics fpmath equivalents for bit-identical results. " +
                                "Note: System.Math.Sqrt is NOT flagged — IEEE 754 mandates correctly-rounded sqrt.");

        private static readonly DiagnosticDescriptor RuleNoReplacement = new DiagnosticDescriptor(
            id:                 DiagnosticId,
            title:              "System.Math transcendental used in Burst context",
            messageFormat:      "'{0}' routes to platform-native libm and breaks cross-platform determinism. " +
                                "No fixed-point replacement is currently available in fpmath — consider avoiding " +
                                "this operation or implementing a deterministic approximation.",
            category:           "Determinism",
            defaultSeverity:    DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description:        "System.Math.Sin/Cos/Tan/Atan/Atan2/Asin/Acos/Pow/Log/Exp produce platform-dependent " +
                                "results (different on x64, ARM64, WASM). Inside [BurstCompile] contexts, " +
                                "use Valkarn Mathematics fpmath equivalents for bit-identical results. " +
                                "Note: System.Math.Sqrt is NOT flagged — IEEE 754 mandates correctly-rounded sqrt.");

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(RuleWithReplacement, RuleNoReplacement);

        // Transcendentals that are non-deterministic across platforms.
        // NOTE: Sqrt is intentionally excluded — IEEE 754-2008/2019 Section 5.3.1 mandates
        // that sqrt() is correctly-rounded, so it produces bit-identical results on all
        // IEEE 754 compliant platforms (x64, ARM64, WASM with Burst). Flagging it would
        // be a false positive.
        private static readonly ImmutableHashSet<string> NonDeterministicMethods =
            ImmutableHashSet.Create("Sin", "Cos", "Tan", "Atan", "Atan2", "Asin", "Acos", "Pow", "Log", "Exp");

        // fpmath replacements that exist for a subset of the flagged methods.
        // Methods absent from this dictionary have no fpmath equivalent — a different
        // diagnostic message is emitted for those (see AnalyzeInvocation).
        private static readonly ImmutableDictionary<string, string> Replacement =
            ImmutableDictionary<string, string>.Empty
                .Add("Sin",   "sin")
                .Add("Cos",   "cos")
                .Add("Atan2", "atan2");

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSyntaxNodeAction(AnalyzeInvocation, SyntaxKind.InvocationExpression);
        }

        private void AnalyzeInvocation(SyntaxNodeAnalysisContext context)
        {
            var invocation = (InvocationExpressionSyntax)context.Node;

            // Must be a member access: System.Math.Sin(...) or Math.Sin(...)
            if (invocation.Expression is not MemberAccessExpressionSyntax memberAccess)
                return;

            string methodName = memberAccess.Name.Identifier.Text;
            if (!NonDeterministicMethods.Contains(methodName))
                return;

            // Verify the receiver is System.Math
            var symbolInfo = context.SemanticModel.GetSymbolInfo(invocation);
            if (symbolInfo.Symbol is not IMethodSymbol method) return;
            if (method.ContainingType?.ToDisplayString() != "System.Math") return;

            // Check if this invocation is inside a Burst context
            if (!IsInsideBurstContext(invocation, context.SemanticModel))
                return;

            if (Replacement.TryGetValue(methodName, out string? replacement))
            {
                // fpmath equivalent exists — tell the developer exactly what to use.
                context.ReportDiagnostic(Diagnostic.Create(
                    RuleWithReplacement,
                    invocation.GetLocation(),
                    $"System.Math.{methodName}",
                    replacement));
            }
            else
            {
                // No fpmath equivalent — avoid implying one exists.
                context.ReportDiagnostic(Diagnostic.Create(
                    RuleNoReplacement,
                    invocation.GetLocation(),
                    $"System.Math.{methodName}"));
            }
        }

        private static bool IsInsideBurstContext(SyntaxNode node, SemanticModel model)
        {
            // Walk up the syntax tree looking for a method/struct with [BurstCompile]
            // or a struct implementing IJob / IJobParallelFor
            foreach (var ancestor in node.Ancestors())
            {
                if (ancestor is MethodDeclarationSyntax method)
                {
                    if (HasBurstCompileAttribute(method.AttributeLists, model))
                        return true;
                }

                if (ancestor is StructDeclarationSyntax structDecl)
                {
                    if (HasBurstCompileAttribute(structDecl.AttributeLists, model))
                        return true;
                    if (ImplementsJobInterface(structDecl, model))
                        return true;
                }
            }
            return false;
        }

        private static bool HasBurstCompileAttribute(
            SyntaxList<AttributeListSyntax> attributeLists,
            SemanticModel model)
        {
            foreach (var attrList in attributeLists)
                foreach (var attr in attrList.Attributes)
                {
                    var sym = model.GetSymbolInfo(attr).Symbol;
                    if (sym?.ContainingType?.ToDisplayString() == "Unity.Burst.BurstCompileAttribute")
                        return true;
                    // Fallback: name check for cases where the symbol can't resolve
                    string name = attr.Name.ToString();
                    if (name == "BurstCompile" || name == "Unity.Burst.BurstCompile")
                        return true;
                }
            return false;
        }

        private static bool ImplementsJobInterface(
            StructDeclarationSyntax structDecl,
            SemanticModel model)
        {
            if (structDecl.BaseList == null) return false;
            var declared = model.GetDeclaredSymbol(structDecl);
            if (declared == null) return false;
            return declared.Interfaces.Any(i =>
                i.Name is "IJob" or "IJobParallelFor" or "IJobFor" or "IJobChunk");
        }
    }
}
