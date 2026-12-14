namespace Architecture.Tests.Support;

/// <summary>A vertical slice: a folder named after a use case under <c>Features/</c> of one module.</summary>
internal sealed record SliceLocation(string Module, string Slice);

/// <summary>Locates and parses the repository's C# sources. Parsing runs once per test process.</summary>
internal static class SourceRepository
{
    /// <summary>Bounded contexts named in AGENTS.md section 2. Modules that do not exist yet still constrain other code.</summary>
    public static IReadOnlyList<string> BoundedContexts { get; } =
        ["IdentityAndStaff", "ShiftManagement", "SchedulingEngine", "AuditAndOverrides"];

    /// <summary>The composition root project. It may reference a module's root namespace; nothing else may.</summary>
    public const string HostProject = "Sofia.Api";

    private static readonly Lazy<string> RepositoryRoot = new(FindRepositoryRoot);

    private static readonly Lazy<IReadOnlyList<CSharpSourceFile>> ProductionCache = new(() => Load("src"));

    private static readonly Lazy<IReadOnlyList<CSharpSourceFile>> AllCache = new(() => Load("src", "tests"));

    /// <summary>Production code under <c>src/</c>.</summary>
    public static IReadOnlyList<CSharpSourceFile> ProductionSources => ProductionCache.Value;

    /// <summary>Production code under <c>src/</c> plus test projects under <c>tests/</c>.</summary>
    public static IReadOnlyList<CSharpSourceFile> AllSources => AllCache.Value;

    /// <summary>Names of the module folders that currently exist under <c>src/Modules/</c>.</summary>
    public static IReadOnlyList<string> ModuleDirectories() =>
        Directory.GetDirectories(Path.Combine(RepositoryRoot.Value, "src", "Modules"))
            .Select(path => new DirectoryInfo(path).Name)
            .ToList();

    /// <summary>
    /// The owner of a file: a module name for <c>src/Modules/&lt;M&gt;/</c> and <c>tests/Modules/&lt;M&gt;.*/</c>,
    /// <see cref="HostProject"/> for the host, or null for anything else.
    /// </summary>
    public static string? OwnerOf(string relativePath)
    {
        var segments = relativePath.Split('/');
        if (segments.Length > 3 && segments[0] == "src" && segments[1] == "Modules")
        {
            return segments[2];
        }

        if (segments.Length > 2 && segments[0] == "src" && segments[1] == HostProject)
        {
            return HostProject;
        }

        if (segments.Length > 3 && segments[0] == "tests" && segments[1] == "Modules")
        {
            return segments[2].Split('.')[0];
        }

        return null;
    }

    public static bool IsModuleSource(string relativePath) => relativePath.StartsWith("src/Modules/", StringComparison.Ordinal);

    /// <summary>The layer folder directly under a module (for example <c>Domain</c>), or null outside a module.</summary>
    public static string? ModuleLayerOf(string relativePath)
    {
        var segments = relativePath.Split('/');
        return segments.Length > 4 && segments[0] == "src" && segments[1] == "Modules" ? segments[3] : null;
    }

    /// <summary>The slice a file belongs to, or null when it is not inside <c>Features/&lt;Slice&gt;/</c>.</summary>
    public static SliceLocation? SliceOf(string relativePath)
    {
        var segments = relativePath.Split('/');
        return segments.Length > 5 && segments[0] == "src" && segments[1] == "Modules" && segments[3] == "Features"
            ? new SliceLocation(segments[2], segments[4])
            : null;
    }

    public static bool IsBuildOutput(string relativePath) =>
        relativePath.Split('/').Any(segment => segment is "bin" or "obj");

    private static IReadOnlyList<CSharpSourceFile> Load(params string[] relativeDirectories)
    {
        var files = new List<CSharpSourceFile>();
        foreach (var relativeDirectory in relativeDirectories)
        {
            var directory = Path.Combine(RepositoryRoot.Value, relativeDirectory);
            foreach (var path in Directory.EnumerateFiles(directory, "*.cs", SearchOption.AllDirectories))
            {
                var relativePath = Path.GetRelativePath(RepositoryRoot.Value, path).Replace(Path.DirectorySeparatorChar, '/');
                if (IsBuildOutput(relativePath))
                {
                    continue;
                }

                files.Add(CSharpSourceFile.Parse(relativePath, File.ReadAllText(path)));
            }
        }

        return files.OrderBy(file => file.RelativePath, StringComparer.Ordinal).ToList();
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Sofia.slnx")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Could not locate the repository root (Sofia.slnx).");
    }
}
