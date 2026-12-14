using System.Reflection;
using NetArchTest.Rules;

namespace Ticketing.Architecture.Tests;

/// <summary>
/// Facts about the solution that the architecture rules need: which assemblies exist,
/// which modules exist, and how to find rule violations.
/// Convention: assembly name == root namespace == Ticketing.{Module}.{Layer}.
/// </summary>
internal static class SolutionModel
{
    public static readonly string[] Layers = ["Domain", "Application", "Infrastructure", "Api"];

    private static readonly Lazy<string> _repositoryRoot = new(FindRepositoryRoot);
    private static readonly Lazy<IReadOnlyList<Assembly>> _assemblies = new(LoadAssemblies);

    /// <summary>All Ticketing.* assemblies copied next to the test assembly (i.e. project-referenced).</summary>
    public static IReadOnlyList<Assembly> Assemblies => _assemblies.Value;

    /// <summary>Business modules = folders directly under src/ except the infrastructure ones.</summary>
    public static IReadOnlyList<string> ModuleNames { get; } = Directory
        .GetDirectories(Path.Combine(_repositoryRoot.Value, "src"))
        .Select(d => Path.GetFileName(d)!)
        .Where(name => name is not ("Shared" or "Host"))
        .Order(StringComparer.Ordinal)
        .ToList();

    /// <summary>Every .csproj under src/, by project (= assembly) name.</summary>
    public static IReadOnlyList<string> SourceProjectNames { get; } = Directory
        .EnumerateFiles(Path.Combine(_repositoryRoot.Value, "src"), "*.csproj", SearchOption.AllDirectories)
        .Select(p => Path.GetFileNameWithoutExtension(p)!)
        .Order(StringComparer.Ordinal)
        .ToList();

    /// <summary>Assemblies named Ticketing.{Module}.{Layer}.</summary>
    public static IEnumerable<(Assembly Assembly, string Module, string Layer)> LayerAssemblies() =>
        Assemblies
            .Select(a => (Assembly: a, Parts: a.GetName().Name!.Split('.')))
            .Where(x => x.Parts.Length == 3 && x.Parts[0] == "Ticketing")
            .Select(x => (x.Assembly, Module: x.Parts[1], Layer: x.Parts[2]));

    /// <summary>
    /// Returns the names of types in <paramref name="assembly"/> that depend on any of the forbidden namespaces.
    /// Empty list = rule satisfied.
    /// </summary>
    public static IReadOnlyList<string> FindViolations(Assembly assembly, params string[] forbiddenNamespaces)
    {
        var result = Types.InAssembly(assembly)
            .ShouldNot()
            .HaveDependencyOnAny(forbiddenNamespaces)
            .GetResult();

        return result.IsSuccessful ? [] : (result.FailingTypeNames ?? []).ToList();
    }

    private static List<Assembly> LoadAssemblies() => Directory
        .EnumerateFiles(AppContext.BaseDirectory, "Ticketing.*.dll")
        .Where(path => !Path.GetFileNameWithoutExtension(path).EndsWith(".Tests", StringComparison.Ordinal))
        .Select(Assembly.LoadFrom)
        .ToList();

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "global.json")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName
            ?? throw new InvalidOperationException("Could not locate the repository root (global.json) from " + AppContext.BaseDirectory);
    }
}
