using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;

namespace BossMod.SourceGen;

public static class LocalizationKeys
{
    private const string ConfigNode = "BossMod.ConfigNode";
    private const string ConfigDisplay = "BossMod.ConfigDisplayAttribute";
    private const string SectionStart = "BossMod.SectionStartAttribute";
    private const string PropertyDisplay = "BossMod.PropertyDisplayAttribute";
    private const string PropertyCombo = "BossMod.PropertyComboAttribute";
    private const string GroupDetails = "BossMod.GroupDetailsAttribute";
    private const string GroupPreset = "BossMod.GroupPresetAttribute";
    private const string NotLocalized = "BossMod.NotLocalizedAttribute";

    public static SortedSet<string> CollectAll(Compilation compilation)
    {
        var output = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var tree in compilation.SyntaxTrees)
        {
            var model = compilation.GetSemanticModel(tree);
            foreach (var node in tree.GetRoot().DescendantNodes())
            {
                if (node is BaseTypeDeclarationSyntax && model.GetDeclaredSymbol(node) is INamedTypeSymbol type)
                {
                    CollectType(type, output);
                }
                else if (IsLocCall(node))
                {
                    CollectCall((InvocationExpressionSyntax)node, model, output);
                }
            }
        }
        return output;
    }

    public static bool IsLocCall(SyntaxNode node)
        => node is InvocationExpressionSyntax
        {
            ArgumentList.Arguments.Count: > 0,
            Expression: MemberAccessExpressionSyntax
            {
                Expression: IdentifierNameSyntax { Identifier.ValueText: "Loc" },
                Name.Identifier.ValueText: "T" or "F" or "N"
            }
        };

    public static void CollectCall(InvocationExpressionSyntax call, SemanticModel model, ICollection<string> output)
        => CollectExpression(call.ArgumentList.Arguments[0].Expression, model, output);

    public static void CollectType(INamedTypeSymbol type, ICollection<string> output)
    {
        if (type.TypeKind == TypeKind.Enum)
        {
            CollectEnum(type, false, output);
            return;
        }

        if (type.TypeKind != TypeKind.Class || !SourceGenUtilities.InheritsFrom(type, ConfigNode))
        {
            return;
        }

        if (SourceGenUtilities.Attribute(type, ConfigDisplay) is { } display)
        {
            foreach (var argument in display.NamedArguments)
            {
                if (argument.Key == "Name")
                {
                    Add(argument.Value, output);
                }
            }
        }

        foreach (var member in type.GetMembers())
        {
            if (member is IFieldSymbol { IsStatic: false } field)
            {
                CollectField(field, output);
            }
        }
    }

    private static void CollectField(IFieldSymbol field, ICollection<string> output)
    {
        if (SourceGenUtilities.Attribute(field, PropertyDisplay) is not { } display)
        {
            return;
        }

        AddDisplay(display, output);
        foreach (var attribute in field.GetAttributes())
        {
            if (attribute.AttributeClass is { } attributeClass && (SourceGenUtilities.HasMetadataName(attributeClass, SectionStart)
                || SourceGenUtilities.HasMetadataName(attributeClass, PropertyCombo) || SourceGenUtilities.HasMetadataName(attributeClass, GroupDetails)
                || SourceGenUtilities.HasMetadataName(attributeClass, GroupPreset)))
            {
                foreach (var argument in attribute.ConstructorArguments)
                {
                    Add(argument, output);
                }
            }
        }

        if (field.Type is INamedTypeSymbol { TypeKind: TypeKind.Enum } enumType)
        {
            CollectEnum(enumType, true, output);
        }
    }

    private static void CollectEnum(INamedTypeSymbol type, bool shown, ICollection<string> output)
    {
        var fields = new List<(IFieldSymbol Field, AttributeData? Display)>();
        foreach (var member in type.GetMembers())
        {
            if (member is IFieldSymbol { HasConstantValue: true } field)
            {
                var display = SourceGenUtilities.Attribute(field, PropertyDisplay);
                shown |= display != null;
                fields.Add((field, display));
            }
        }

        if (!shown)
        {
            return;
        }

        foreach (var (field, display) in fields)
        {
            if (SourceGenUtilities.Attribute(field, NotLocalized) != null)
            {
                continue;
            }

            if (display != null)
            {
                AddDisplay(display, output);
            }
            else
            {
                AddText(field.Name, output);
            }
        }
    }

    private static void CollectExpression(ExpressionSyntax expression, SemanticModel model, ICollection<string> output)
    {
        switch (expression)
        {
            case ParenthesizedExpressionSyntax parenthesized:
                CollectExpression(parenthesized.Expression, model, output);
                return;
            case ConditionalExpressionSyntax conditional:
                CollectExpression(conditional.WhenTrue, model, output);
                CollectExpression(conditional.WhenFalse, model, output);
                return;
            case SwitchExpressionSyntax switchExpression:
                foreach (var arm in switchExpression.Arms)
                {
                    CollectExpression(arm.Expression, model, output);
                }
                return;
        }

        if (model.GetConstantValue(expression) is { HasValue: true, Value: string text })
        {
            AddText(text, output);
        }
    }

    private static void AddDisplay(AttributeData display, ICollection<string> output)
    {
        if (display.AttributeConstructor is not { } constructor)
        {
            return;
        }

        for (var i = 0; i < constructor.Parameters.Length; ++i)
        {
            if (constructor.Parameters[i].Name is "label" or "tooltip")
            {
                Add(display.ConstructorArguments[i], output);
            }
        }
    }

    private static void Add(TypedConstant constant, ICollection<string> output)
    {
        if (constant.Kind == TypedConstantKind.Array)
        {
            if (!constant.IsNull)
            {
                foreach (var value in constant.Values)
                {
                    Add(value, output);
                }
            }
        }
        else if (constant.Value is string text)
        {
            AddText(text, output);
        }
    }

    private static void AddText(string text, ICollection<string> output)
    {
        foreach (var c in text)
        {
            if (char.IsLetter(c))
            {
                output.Add(text);
                return;
            }
        }
    }
}
