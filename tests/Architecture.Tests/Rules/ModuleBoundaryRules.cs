using Architecture.Tests.Support;

namespace Architecture.Tests.Rules;

/// <summary>Bounded-context isolation: modules interact only through public Contracts or the host composition root.</summary>
internal static class ModuleBoundaryRules
{
    /// <summary>Sibling layers that a layer inside one module must not reference.</summary>
    private static readonly IReadOnlyDictionary<string, string[]> ForbiddenLayerDependencies =
        new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["Domain"] = ["Infrastructure", "Features"],
            ["Contracts"] = ["Infrastructure", "Features"],
        };

    /// <summary>
    /// Finds references from one owner to another module's namespace. Only the module's <c>Contracts</c> namespace
    /// is public to other modules. The host may also reference the module's root namespace (its composition root).
    /// Domain, Infrastructure, and Features are all internal.
    /// </summary>
    public static IReadOnlyList<string> FindInternalModuleReferences(IEnumerable<CSharpSourceFile> files)
    {
        var violations = new List<string>();
        foreach (var file in files)
        {
            var owner = SourceRepository.OwnerOf(file.RelativePath);
            foreach (var reference in file.References)
            {
                var module = NamespaceNames.FirstSegment(reference.Name);
                if (module is null || module == owner || !SourceRepository.BoundedContexts.Contains(module))
                {
                    continue;
                }

                if (NamespaceNames.IsWithin(reference.Name, $"{module}.Contracts"))
                {
                    continue;
                }

                if (owner == SourceRepository.HostProject && reference.Name == module)
                {
                    continue;
                }

                violations.Add(file.Describe(
                    reference.Line,
                    $"'{reference.Name}' is internal to module '{module}'; reference '{module}.Contracts' instead"));
            }
        }

        return violations;
    }

    /// <summary>Within one module, the Domain and Contracts layers must not depend on Infrastructure or Features.</summary>
    public static IReadOnlyList<string> FindLayerViolations(IReadOnlyList<CSharpSourceFile> files)
    {
        var violations = new List<string>();
        foreach (var file in files)
        {
            var module = SourceRepository.IsModuleSource(file.RelativePath) ? SourceRepository.OwnerOf(file.RelativePath) : null;
            var layer = SourceRepository.ModuleLayerOf(file.RelativePath);
            if (module is null || layer is null || !ForbiddenLayerDependencies.TryGetValue(layer, out var forbiddenLayers))
            {
                continue;
            }

            foreach (var (source, reference) in ReferenceScope.Effective(file, files))
            {
                foreach (var forbidden in forbiddenLayers)
                {
                    if (NamespaceNames.IsWithin(reference.Name, $"{module}.{forbidden}"))
                    {
                        violations.Add(source.Describe(
                            reference.Line,
                            $"'{layer}' layer must not depend on '{module}.{forbidden}'"));
                    }
                }
            }
        }

        return violations;
    }

    /// <summary>Every module folder under <c>src/Modules</c> must be declared in <see cref="SourceRepository.BoundedContexts"/>.</summary>
    public static IReadOnlyList<string> FindUndeclaredModuleDirectories(IEnumerable<string> directories) =>
        directories
            .Where(directory => !SourceRepository.BoundedContexts.Contains(directory))
            .Select(directory => $"src/Modules/{directory} is not declared in the bounded-context catalogue (AGENTS.md section 2)")
            .ToList();
}
