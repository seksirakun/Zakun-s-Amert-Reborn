using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace ZamertNext.Translations;

internal static class Program
{
    private static readonly string[] Codes = { "ru", "zh", "ko" };
    private static readonly HashSet<string> Found = new(StringComparer.Ordinal);

    private static int Main()
    {
        string repository = AppContext.BaseDirectory;
        while (repository != null && !Directory.Exists(Path.Combine(repository, "Tools", "Nextgen")))
            repository = Path.GetDirectoryName(repository);
        if (repository == null)
        {
            Console.Error.WriteLine("Run this from inside the ZAMERT repository.");
            return 2;
        }

        List<(string File, SyntaxNode Root)> trees = Parse(repository);
        Collect(trees);
        int missing = Formats(trees);
        foreach (string code in Codes)
        {
            Dictionary<string, string> table = JsonSerializer.Deserialize<Dictionary<string, string>>(
                File.ReadAllText(Path.Combine(repository, "ZAMERT", "Nextgen", "Lang", code + ".json")));
            List<string> without = Found.Where(x => !table.ContainsKey(x)).OrderBy(x => x, StringComparer.Ordinal).ToList();
            Console.WriteLine(code + ".json: " + without.Count + " of " + Found.Count + " texts of the code have no translation");
            if (without.Count > 0)
                Console.WriteLine(JsonSerializer.Serialize(without, new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
            missing += without.Count;
        }

        return missing == 0 ? 0 : 1;
    }

    private static List<(string File, SyntaxNode Root)> Parse(string repository)
    {
        return new[] { "ZAMERT/Nextgen", "Tools/Nextgen/Editor", "Tools/Nextgen/Logic", "Tools/Nextgen/Components" }
            .SelectMany(x => Directory.GetFiles(Path.Combine(repository, x), "*.cs", SearchOption.AllDirectories))
            .Append(Path.Combine(repository, "ZAMERT", "ZamertCommands.cs"))
            .Select(x => (x.Replace('\\', '/'), CSharpSyntaxTree.ParseText(File.ReadAllText(x)).GetRoot()))
            .Where(x => !x.Item1.Contains("/bin/") && !x.Item1.Contains("/obj/"))
            .ToList();
    }

    private static int Formats(List<(string File, SyntaxNode Root)> trees)
    {
        int checkedTemplates = 0, problems = 0;
        foreach ((string file, SyntaxNode root) in trees)
            foreach (InvocationExpressionSyntax call in root.DescendantNodes().OfType<InvocationExpressionSyntax>())
            {
                if (call.Expression.ToString() is not ("ZText.F" or "ZText.FTr"))
                    continue;

                SeparatedSyntaxList<ArgumentSyntax> arguments = call.ArgumentList.Arguments;
                string template = Constant(arguments[0].Expression);
                if (template == null)
                    continue;

                checkedTemplates++;
                int values = arguments.Count - 1;
                HashSet<int> used = Regex.Matches(template.Replace("{{", "").Replace("}}", ""), @"\{(\d+)[^{}]*\}").Select(x => int.Parse(x.Groups[1].Value)).ToHashSet();
                string problem = null;
                if (used.Any(x => x >= values))
                    problem = "asks for more values than it gets";
                else if (used.Count < values)
                    problem = "does not use every value";
                else
                    try
                    {
                        string.Format(template, new object[values]);
                    }
                    catch (FormatException)
                    {
                        problem = "has a curly bracket that is not doubled";
                    }

                if (problem == null)
                    continue;
                problems++;
                Console.WriteLine(file + ":" + (call.GetLocation().GetLineSpan().StartLinePosition.Line + 1) + ": the template " + problem + ": " + template);
            }

        Console.WriteLine(checkedTemplates + " message templates checked, " + problems + " broken");
        return problems;
    }

    private static string Constant(ExpressionSyntax e) => e switch
    {
        LiteralExpressionSyntax literal when literal.IsKind(SyntaxKind.StringLiteralExpression) => literal.Token.ValueText,
        ParenthesizedExpressionSyntax inner => Constant(inner.Expression),
        BinaryExpressionSyntax binary when binary.IsKind(SyntaxKind.AddExpression) && Constant(binary.Left) is { } left && Constant(binary.Right) is { } right => left + right,
        _ => null,
    };

    private static void Collect(List<(string File, SyntaxNode Root)> trees)
    {

        Dictionary<string, List<(int English, int Count, int Optional)>> pairs = new();
        foreach ((string _, SyntaxNode root) in trees)
            foreach (SyntaxNode node in root.DescendantNodes())
            {
                (string name, ParameterListSyntax list) = node switch
                {
                    MethodDeclarationSyntax method => (method.Identifier.Text, method.ParameterList),
                    ConstructorDeclarationSyntax constructor => (constructor.Identifier.Text, constructor.ParameterList),
                    LocalFunctionStatementSyntax local => (local.Identifier.Text, local.ParameterList),
                    _ => (null, null),
                };
                if (name == null)
                    continue;

                List<string> names = list.Parameters.Select(x => x.Identifier.Text).ToList();
                for (int i = 0; i + 1 < names.Count; i++)
                    if (names[i] is "en" or "english" && names[i + 1] is "tr" or "turkish" || names[i + 1] == names[i] + "Tr" || names[i + 1] == names[i] + "Turkish")
                    {
                        if (!pairs.TryGetValue(name, out List<(int, int, int)> entries))
                            pairs[name] = entries = new List<(int, int, int)>();
                        entries.Add((i, names.Count, list.Parameters.Count(x => x.Default != null || x.Modifiers.Any(m => m.IsKind(SyntaxKind.ParamsKeyword)))));
                    }
            }

        foreach ((string file, SyntaxNode root) in trees)
            foreach (SyntaxNode node in root.DescendantNodes())
            {
                if (node is LiteralExpressionSyntax literal && literal.IsKind(SyntaxKind.StringLiteralExpression) && file.Contains("/Tools/"))
                    Labels(literal.Token.ValueText);

                (string name, ArgumentListSyntax arguments) = node switch
                {
                    InvocationExpressionSyntax call => (call.Expression switch
                    {
                        MemberAccessExpressionSyntax member => member.Name.Identifier.Text,
                        IdentifierNameSyntax identifier => identifier.Identifier.Text,
                        MemberBindingExpressionSyntax binding => binding.Name.Identifier.Text,
                        _ => null,
                    }, call.ArgumentList),
                    ObjectCreationExpressionSyntax made => (made.Type.ToString(), made.ArgumentList),
                    ConstructorInitializerSyntax initializer when initializer.Parent?.Parent is ClassDeclarationSyntax type
                        => (type.BaseList?.Types.FirstOrDefault()?.Type.ToString(), initializer.ArgumentList),
                    _ => (null, null),
                };
                if (name == null || arguments == null || !pairs.TryGetValue(name, out List<(int English, int Count, int Optional)> positions))
                    continue;

                foreach ((int english, int count, int optional) in positions)
                    if (arguments.Arguments.Count <= count && arguments.Arguments.Count >= count - optional && english + 1 < arguments.Arguments.Count
                        && IsText(arguments.Arguments[english + 1].Expression))
                        Text(arguments.Arguments[english].Expression);
            }
    }

    private static bool IsText(ExpressionSyntax e) => e is LiteralExpressionSyntax l && l.IsKind(SyntaxKind.StringLiteralExpression)
        || e is ParenthesizedExpressionSyntax or ConditionalExpressionSyntax or BinaryExpressionSyntax
        || e is InvocationExpressionSyntax call && call.Expression.ToString() is "ZText.F" or "ZText.FTr";

    private static void Text(ExpressionSyntax e)
    {
        switch (e)
        {
            case LiteralExpressionSyntax literal when literal.IsKind(SyntaxKind.StringLiteralExpression):
                Add(literal.Token.ValueText);
                break;
            case ParenthesizedExpressionSyntax inner:
                Text(inner.Expression);
                break;
            case ConditionalExpressionSyntax choice:
                Text(choice.WhenTrue);
                Text(choice.WhenFalse);
                break;
            case BinaryExpressionSyntax binary:
                Text(binary.Left);
                Text(binary.Right);
                break;
            case InvocationExpressionSyntax call when call.Expression.ToString() == "ZText.F":
                foreach (ArgumentSyntax argument in call.ArgumentList.Arguments)
                    Text(argument.Expression);
                break;
            case ObjectCreationExpressionSyntax made when made.Type.ToString() == "ZText" && made.ArgumentList?.Arguments.Count > 0:
                Text(made.ArgumentList.Arguments[0].Expression);
                break;
        }
    }

    private static void Labels(string text)
    {
        if (!text.Contains('|') || text.StartsWith('|') || text.EndsWith('|'))
            return;
        foreach (string part in text.Split(';'))
        {
            string[] pieces = part.Split('|');
            if (pieces.Length != 2 || !pieces[0].Any(char.IsLetter) || !pieces[1].Any(char.IsLetter))
                continue;
            string english = pieces[0];
            int equals = english.IndexOf('=');
            if (equals > 0 && !english.Substring(0, equals).Contains(' '))
                english = english.Substring(equals + 1);
            Add(english);
        }
    }

    private static void Add(string text)
    {
        if (text.Any(char.IsLetter))
            Found.Add(text);
    }
}
