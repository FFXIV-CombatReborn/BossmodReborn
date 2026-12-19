#:project ../BossMod.SourceGen/BossMod.SourceGen.csproj
#:package Microsoft.CodeAnalysis.CSharp@5.9.0

using BossMod.SourceGen;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Text;

var root = FindSolutionRoot(Environment.CurrentDirectory);
if (root == null)
{
    Console.Error.WriteLine("Run this from inside the BossmodReborn folder.");
    return 1;
}

var projectDir = Path.Combine(root, "BossMod");
var files = Directory.EnumerateFiles(projectDir, "*.cs", SearchOption.AllDirectories)
    .Where(path => Path.GetRelativePath(projectDir, path).Split(Path.DirectorySeparatorChar)[0] is not ("obj" or "bin"))
    .ToDictionary(path => path, File.ReadAllText);

var dalamudPath = Environment.GetEnvironmentVariable("DALAMUD_HOME") is { Length: > 0 } home
    ? home
    : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "XIVLauncher", "addon", "Hooks", "dev");
var dalamudFile = Path.Combine(dalamudPath, "Dalamud.dll");
if (!File.Exists(dalamudFile))
{
    Console.Error.WriteLine($"Dalamud.dll was not found in {dalamudPath}.");
    return 1;
}

var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
    .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
    .Append(dalamudFile)
    .Select(path => MetadataReference.CreateFromFile(path))
    .ToArray();

SortedSet<string> texts = new(StringComparer.Ordinal);
string[][] configurations = [[], ["DEBUG"]];
foreach (var symbols in configurations)
{
    var options = new CSharpParseOptions(LanguageVersion.Preview, preprocessorSymbols: symbols);
    var sources = files.Select(file => CSharpSyntaxTree.ParseText(file.Value, options, file.Key))
        .Append(CSharpSyntaxTree.ParseText("global using System; global using System.Collections.Generic;", options));
    var compilation = CSharpCompilation.Create("BossMod", sources, references, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
    texts.UnionWith(LocalizationKeys.CollectAll(compilation));
}

var outputPath = Path.Combine(root, "Localization", "en.json");
File.WriteAllText(outputPath, FlatJson.Write(texts.Select(text => KeyValuePair.Create(text, text))), new UTF8Encoding(false));
Console.WriteLine($"Wrote {texts.Count} strings to {outputPath}");
return 0;

static string? FindSolutionRoot(string start)
{
    for (var dir = new DirectoryInfo(start); dir != null; dir = dir.Parent)
    {
        if (File.Exists(Path.Combine(dir.FullName, "BossModReborn.sln")))
        {
            return dir.FullName;
        }
    }
    return null;
}
