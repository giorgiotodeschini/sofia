using Architecture.Tests.Support;

namespace Architecture.Tests.Rules;

/// <summary>What a file can see: its own references plus the global usings declared elsewhere in the same owner.</summary>
internal static class ReferenceScope
{
    public static IEnumerable<(CSharpSourceFile File, NamespaceReference Reference)> Effective(
        CSharpSourceFile file,
        IReadOnlyList<CSharpSourceFile> project)
    {
        foreach (var reference in file.References)
        {
            yield return (file, reference);
        }

        var owner = SourceRepository.OwnerOf(file.RelativePath);
        if (owner is null)
        {
            yield break;
        }

        foreach (var other in project)
        {
            if (ReferenceEquals(other, file) || SourceRepository.OwnerOf(other.RelativePath) != owner)
            {
                continue;
            }

            foreach (var reference in other.References.Where(candidate => candidate.Kind == ReferenceKind.GlobalUsing))
            {
                yield return (other, reference);
            }
        }
    }
}
