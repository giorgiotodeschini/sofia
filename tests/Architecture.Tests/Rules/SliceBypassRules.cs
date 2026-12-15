using System.Text.RegularExpressions;
using Architecture.Tests.Support;

namespace Architecture.Tests.Rules;

/// <summary>
/// No application or slice bypass. Endpoints and the host reach data only through Mediator, so the handler pipeline
/// (validation, authorization, domain invariants) cannot be skipped. Slices do not reference each other.
/// </summary>
internal static partial class SliceBypassRules
{
    [GeneratedRegex(@"\b(?:\w*DbContext\w*|DbSet|IDbContextFactory|UserManager|RoleManager|SignInManager|SaveChangesAsync|SaveChanges)\b|\.\s*Set\s*<")]
    private static partial Regex PersistenceToken { get; }

    [GeneratedRegex(@"\b(?:IMediator|ISender)\b")]
    private static partial Regex MediatorToken { get; }

    [GeneratedRegex(@"(?:^|\.)(?:Microsoft\.EntityFrameworkCore|Npgsql|Infrastructure\.Persistence)(?:\.|$)")]
    private static partial Regex PersistenceNamespace { get; }

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRun { get; }

    /// <summary>Documented direct uses of persistence in endpoint or host code. None exist today.</summary>
    public static IReadOnlyList<BypassException> DocumentedExceptions { get; } = [];

    /// <summary>Endpoint classes: the vertical slice's HTTP entry points.</summary>
    public static IReadOnlyList<CSharpSourceFile> EndpointFiles(IReadOnlyList<CSharpSourceFile> files) =>
        files.Where(IsEndpointFile).ToList();

    public static IReadOnlyList<string> FindPersistenceAccess(IReadOnlyList<CSharpSourceFile> files)
    {
        var violations = new List<string>();
        var usedExceptions = new HashSet<BypassException>();

        foreach (var file in files.Where(IsBypassScope))
        {
            foreach (var reference in file.References.Where(candidate => PersistenceNamespace.IsMatch(candidate.Name)))
            {
                violations.Add(file.Describe(
                    reference.Line,
                    $"endpoint or host code must not depend on persistence namespace '{reference.Name}'"));
            }

            for (var index = 0; index < file.MaskedLines.Count; index++)
            {
                foreach (Match match in PersistenceToken.Matches(file.MaskedLines[index]))
                {
                    var token = WhitespaceRun.Replace(match.Value, string.Empty);
                    var exception = DocumentedExceptions.FirstOrDefault(entry =>
                        entry.File == file.RelativePath && entry.Token == token);
                    if (exception is not null)
                    {
                        usedExceptions.Add(exception);
                        continue;
                    }

                    violations.Add(file.Describe(
                        index + 1,
                        $"endpoint or host code must not use '{token}' directly; dispatch a command or query through IMediator"));
                }
            }
        }

        foreach (var stale in DocumentedExceptions.Where(entry => !usedExceptions.Contains(entry)))
        {
            violations.Add($"Documented bypass exception is no longer needed and must be removed: {stale.File} -> {stale.Token}");
        }

        return violations;
    }

    public static IReadOnlyList<string> FindEndpointsWithoutMediator(IReadOnlyList<CSharpSourceFile> files) =>
        EndpointFiles(files)
            .Where(file => !file.MaskedLines.Any(line => MediatorToken.IsMatch(line)))
            .Select(file => $"{file.RelativePath}: endpoint must dispatch through IMediator or ISender")
            .ToList();

    public static IReadOnlyList<string> FindCrossSliceReferences(IReadOnlyList<CSharpSourceFile> files)
    {
        var violations = new List<string>();
        foreach (var file in files)
        {
            if (SourceRepository.SliceOf(file.RelativePath) is not { } slice)
            {
                continue;
            }

            var prefix = $"{slice.Module}.Features.";
            foreach (var reference in file.References.Where(candidate => candidate.Name.StartsWith(prefix, StringComparison.Ordinal)))
            {
                var target = reference.Name[prefix.Length..].Split('.')[0];
                if (target != slice.Slice)
                {
                    violations.Add(file.Describe(
                        reference.Line,
                        $"slice '{slice.Slice}' must not reference slice '{target}'; share behavior through Mediator requests or Contracts"));
                }
            }
        }

        return violations;
    }

    private static bool IsEndpointFile(CSharpSourceFile file) =>
        file.Types.Any(type => type.Kind == "class" && type.Inherits("IEndpoint"));

    /// <summary>Endpoints and the host are the entry points that must not bypass the pipeline.</summary>
    private static bool IsBypassScope(CSharpSourceFile file) =>
        IsEndpointFile(file) || SourceRepository.OwnerOf(file.RelativePath) == SourceRepository.HostProject;
}
