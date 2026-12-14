using Architecture.Tests.Rules;
using Architecture.Tests.Support;
using Xunit;

namespace Architecture.Tests;

/// <summary>
/// Bounded-context isolation (AGENTS.md sections 2 and 4). Modules under <c>src/Modules/</c> interact only through
/// their public Contracts, or through the host composition root. Test projects are scanned too, so a module's tests
/// cannot reach into another module either.
/// </summary>
public sealed class ModuleBoundaryTests
{
    [Fact]
    public void ModuleInternalsAreNotReferencedFromOutsideTheirModule()
    {
        var violations = ModuleBoundaryRules.FindInternalModuleReferences(SourceRepository.AllSources);

        ArchitectureAssert.NoViolations(
            "Code outside a module may reference only its Contracts namespace (the host may also reference its root namespace)",
            violations);
    }

    [Fact]
    public void DomainAndContractsLayersDoNotDependOnFeaturesOrInfrastructure()
    {
        var violations = ModuleBoundaryRules.FindLayerViolations(SourceRepository.ProductionSources);

        ArchitectureAssert.NoViolations("Domain and Contracts must not depend on Features or Infrastructure", violations);
    }

    [Fact]
    public void EveryModuleFolderIsDeclaredInTheBoundedContextCatalogue()
    {
        var violations = ModuleBoundaryRules.FindUndeclaredModuleDirectories(SourceRepository.ModuleDirectories());

        ArchitectureAssert.NoViolations("Every module folder must be a declared bounded context", violations);
    }
}
