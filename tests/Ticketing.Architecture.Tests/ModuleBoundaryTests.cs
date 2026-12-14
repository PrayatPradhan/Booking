using Ticketing.Architecture.Tests.Fixtures;

namespace Ticketing.Architecture.Tests;

/// <summary>
/// Executable architecture rules (see ADR-0001, docs/02-bounded-contexts.md).
/// Conventions that are not enforced by a test erode; these make the build fail instead.
/// Most rules loop over layer assemblies, so they activate automatically as modules are added.
/// </summary>
[TestFixture]
public sealed class ModuleBoundaryTests
{
    // Infrastructure concerns that inner layers must never touch directly.
    private static readonly string[] _dataAndTransportNamespaces =
    [
        "Microsoft.EntityFrameworkCore",
        "Npgsql",
        "RabbitMQ",
        "Microsoft.AspNetCore",
    ];

    [Test]
    public void EverySourceProject_IsCoveredByTheArchitectureTests()
    {
        // Guards against a silent hole: a new project that nobody referenced here would escape every rule below.
        var loaded = SolutionModel.Assemblies.Select(a => a.GetName().Name!).ToHashSet(StringComparer.Ordinal);

        var uncovered = SolutionModel.SourceProjectNames.Where(name => !loaded.Contains(name)).ToList();

        uncovered.Should().BeEmpty(
            "every project under src/ must be referenced by Ticketing.Architecture.Tests so its boundaries are verified");
    }

    [Test]
    public void SharedKernel_DoesNotDependOnAnyModuleOrTheHost()
    {
        var shared = SolutionModel.Assemblies.Single(a => a.GetName().Name == "Ticketing.Shared");
        var forbidden = SolutionModel.ModuleNames
            .Select(m => $"Ticketing.{m}")
            .Append("Ticketing.Host")
            .ToArray();

        SolutionModel.FindViolations(shared, forbidden).Should().BeEmpty(
            "the shared kernel must not know about business modules; that would be a hidden coupling point");
    }

    [Test]
    public void DomainLayer_DependsOnNothingOutward()
    {
        var violations = SolutionModel.LayerAssemblies()
            .Where(x => x.Layer == "Domain")
            .SelectMany(x => SolutionModel
                .FindViolations(
                    x.Assembly,
                    [.. _dataAndTransportNamespaces,
                     $"Ticketing.{x.Module}.Application",
                     $"Ticketing.{x.Module}.Infrastructure",
                     $"Ticketing.{x.Module}.Api"])
                .Select(type => $"{x.Assembly.GetName().Name}: {type}"))
            .ToList();

        violations.Should().BeEmpty("the domain must be pure: no outer layers, no database, no web, no broker");
    }

    [Test]
    public void ApplicationLayer_DoesNotDependOnInfrastructureOrTransport()
    {
        var violations = SolutionModel.LayerAssemblies()
            .Where(x => x.Layer == "Application")
            .SelectMany(x => SolutionModel
                .FindViolations(
                    x.Assembly,
                    [.. _dataAndTransportNamespaces,
                     $"Ticketing.{x.Module}.Infrastructure",
                     $"Ticketing.{x.Module}.Api"])
                .Select(type => $"{x.Assembly.GetName().Name}: {type}"))
            .ToList();

        violations.Should().BeEmpty("the application layer talks to the outside world through interfaces it owns");
    }

    [Test]
    public void Modules_TalkToEachOtherOnlyThroughContracts()
    {
        var violations = new List<string>();

        foreach (var (assembly, module, _) in SolutionModel.LayerAssemblies())
        {
            // Another module's Domain/Application/Infrastructure/Api is off limits. Its .Contracts is allowed.
            var forbidden = SolutionModel.ModuleNames
                .Where(other => other != module)
                .SelectMany(other => SolutionModel.Layers.Select(layer => $"Ticketing.{other}.{layer}"))
                .ToArray();

            violations.AddRange(SolutionModel
                .FindViolations(assembly, forbidden)
                .Select(type => $"{assembly.GetName().Name}: {type}"));
        }

        violations.Should().BeEmpty("modules may only reference each other's *.Contracts assemblies");
    }

    [Test]
    public void RuleEngine_ActuallyDetectsAViolation()
    {
        // A rule that cannot fail gives false confidence. Prove the machinery catches a known violation.
        var violations = SolutionModel.FindViolations(typeof(DeliberateViolator).Assembly, "System.Net.Http");

        violations.Should().Contain(typeof(DeliberateViolator).FullName);
    }
}
