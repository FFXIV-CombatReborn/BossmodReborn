using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.IO;

namespace BossMod.SourceGen;

public sealed class LocalizationGenerator : IIncrementalGenerator
{
    private const string Category = "BossMod.SourceGen";
    private const char Separator = '\0';

    private static readonly DiagnosticDescriptor OutOfDate = new(
        "BMSG500", "Localization source is out of date",
        "Localization/en.json is out of date ({0} new). Run 'dotnet run Localization/Export.cs' from the solution folder.",
        Category, DiagnosticSeverity.Warning, true);

    private static readonly DiagnosticDescriptor InvalidFile = new(
        "BMSG501", "Localization source cannot be read", "Localization file '{0}' cannot be read: {1}",
        Category, DiagnosticSeverity.Warning, true);

    public void Initialize(IncrementalGeneratorInitializationContext context)
        => Register(context, SourceGenUtilities.DeclaredTypes(context));

    internal static void Register(IncrementalGeneratorInitializationContext context, IncrementalValuesProvider<INamedTypeSymbol> declaredTypes)
    {
        var types = declaredTypes.Select(static (type, _) =>
        {
            var output = new List<string>();
            LocalizationKeys.CollectType(type, output);
            return string.Join(Separator.ToString(), output);
        }).Where(static texts => texts.Length > 0).Collect();

        var calls = context.SyntaxProvider.CreateSyntaxProvider(
            static (node, _) => LocalizationKeys.IsLocCall(node),
            static (syntaxContext, _) =>
            {
                var output = new List<string>();
                LocalizationKeys.CollectCall((InvocationExpressionSyntax)syntaxContext.Node, syntaxContext.SemanticModel, output);
                return string.Join(Separator.ToString(), output);
            }).Where(static texts => texts.Length > 0).Collect();

        var source = context.AdditionalTextsProvider
            .Where(static file => Path.GetFileName(file.Path) == "en.json" && Path.GetFileName(Path.GetDirectoryName(file.Path)) == "Localization")
            .Select(static (file, token) => (file.Path, Text: file.GetText(token)?.ToString() ?? ""))
            .Collect();

        context.RegisterImplementationSourceOutput(types.Combine(calls).Combine(source), static (productionContext, value) =>
        {
            var ((typeTexts, callTexts), files) = value;
            if (files.Length == 0)
            {
                return;
            }

            Dictionary<string, string> exported;
            try
            {
                exported = FlatJson.Parse(files[0].Text);
            }
            catch (FormatException ex)
            {
                productionContext.ReportDiagnostic(Diagnostic.Create(InvalidFile, Location.None, files[0].Path, ex.Message));
                return;
            }

            var current = new HashSet<string>(StringComparer.Ordinal);
            foreach (var texts in typeTexts)
            {
                current.UnionWith(texts.Split(Separator));
            }
            foreach (var texts in callTexts)
            {
                current.UnionWith(texts.Split(Separator));
            }

            var added = 0;
            foreach (var text in current)
            {
                if (!exported.ContainsKey(text))
                {
                    ++added;
                }
            }

            if (added > 0)
            {
                productionContext.ReportDiagnostic(Diagnostic.Create(OutOfDate, Location.None, added));
            }
        });
    }
}
