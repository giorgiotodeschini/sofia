using Architecture.Tests.Support;

namespace Architecture.Tests.Rules;

/// <summary>A namespace prefix that Domain code must not depend on, and why.</summary>
internal sealed record ForbiddenDependency(string NamespacePrefix, string Concern);

/// <summary>Domain purity: Domain types stay free of persistence, web, mediation, transport, and serialization concerns.</summary>
internal static class DomainPurityRules
{
    public static IReadOnlyList<ForbiddenDependency> ForbiddenDependencies { get; } =
    [
        new("Microsoft.EntityFrameworkCore", "EF Core persistence"),
        new("Npgsql", "the PostgreSQL provider"),
        new("System.Data", "ADO.NET persistence"),
        new("System.ComponentModel.DataAnnotations", "persistence and validation attributes"),
        new("Microsoft.AspNetCore", "ASP.NET Core, Minimal APIs, or ASP.NET Core Identity"),
        new("Mediator", "Mediator dispatch (application layer)"),
        new("FluentValidation", "the validation framework (application layer)"),
        new("System.Net", "transport"),
        new("Grpc", "transport"),
        new("System.Text.Json", "serialization"),
        new("Newtonsoft.Json", "serialization"),
        new("System.Runtime.Serialization", "serialization"),
        new("System.Xml.Serialization", "serialization"),
        new("Microsoft.Extensions.DependencyInjection", "dependency-injection composition"),
        new("Microsoft.Extensions.Hosting", "host runtime"),
        new("Microsoft.Extensions.Logging", "logging infrastructure"),
    ];

    /// <summary>
    /// Accepted dependencies. The Identity aggregate root is a recorded decision: <c>ApplicationUser : IdentityUser&lt;Guid&gt;</c>
    /// (openspec/changes/archive/2026-11-12-identity-staff-operator-registration/design.md, D1). The entry expires if the dependency goes.
    /// </summary>
    public static IReadOnlyList<DocumentedException> DocumentedExceptions { get; } =
    [
        new(
            "src/Modules/IdentityAndStaff/Domain/Accounts/ApplicationUser.cs",
            "Microsoft.AspNetCore.Identity",
            "ApplicationUser extends IdentityUser<Guid> as the operator aggregate root (design D1)."),
    ];

    public static IReadOnlyList<string> FindViolations(IReadOnlyList<CSharpSourceFile> files)
    {
        var violations = new List<string>();
        var usedExceptions = new HashSet<DocumentedException>();

        foreach (var file in files.Where(IsDomainFile))
        {
            foreach (var (source, reference) in ReferenceScope.Effective(file, files))
            {
                var forbidden = ForbiddenDependencies
                    .FirstOrDefault(entry => NamespaceNames.IsWithin(reference.Name, entry.NamespacePrefix));
                if (forbidden is null)
                {
                    continue;
                }

                var exception = DocumentedExceptions.FirstOrDefault(entry =>
                    entry.File == source.RelativePath && NamespaceNames.IsWithin(reference.Name, entry.Namespace));
                if (exception is not null)
                {
                    usedExceptions.Add(exception);
                    continue;
                }

                violations.Add(source.Describe(
                    reference.Line,
                    $"Domain must not depend on {forbidden.Concern} ('{reference.Name}')"));
            }
        }

        foreach (var stale in DocumentedExceptions.Where(entry => !usedExceptions.Contains(entry)))
        {
            violations.Add($"Documented exception is no longer needed and must be removed: {stale.File} -> {stale.Namespace}");
        }

        return violations;
    }

    private static bool IsDomainFile(CSharpSourceFile file) =>
        SourceRepository.IsModuleSource(file.RelativePath) && SourceRepository.ModuleLayerOf(file.RelativePath) == "Domain";
}
