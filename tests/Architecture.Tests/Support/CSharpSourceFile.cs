using System.Text.RegularExpressions;

namespace Architecture.Tests.Support;

/// <summary>How a namespace or type path reached a source file.</summary>
internal enum ReferenceKind
{
    /// <summary>A <c>using</c> directive.</summary>
    Using,

    /// <summary>A <c>global using</c> directive, which applies to every file of the same project.</summary>
    GlobalUsing,

    /// <summary>A dotted name written inline in code, such as <c>Microsoft.EntityFrameworkCore.DbContext</c>.</summary>
    Qualified,
}

/// <summary>A namespace or type path referenced by a source file.</summary>
internal sealed record NamespaceReference(string Name, int Line, ReferenceKind Kind);

/// <summary>A class, record, struct, interface, or enum declared in a source file.</summary>
internal sealed record TypeDeclaration(
    string Kind,
    string Name,
    IReadOnlyList<string> Modifiers,
    string BaseList,
    int Line)
{
    public bool HasModifier(string modifier) => Modifiers.Contains(modifier);

    /// <summary>True when the base list names <paramref name="typeName"/> as a whole word.</summary>
    public bool Inherits(string typeName) =>
        Regex.IsMatch(BaseList, $@"\b{Regex.Escape(typeName)}\b");

    /// <summary>True when any base type name ends with <paramref name="suffix"/>.</summary>
    public bool InheritsNameEndingWith(string suffix) =>
        Regex.IsMatch(BaseList, $@"\b\w*{Regex.Escape(suffix)}\b");
}

/// <summary>
/// A C# file reduced to the facts the architecture rules need: namespace, namespace references, and type
/// declarations. Comments and literal contents are masked first, so mentions inside them never count.
/// </summary>
internal sealed partial class CSharpSourceFile
{
    [GeneratedRegex(@"^\s*(?<global>global\s+)?using\s+(?:static\s+)?(?:[A-Za-z_]\w*\s*=\s*)?(?<target>[A-Za-z_][\w.]*)\s*;\s*$")]
    private static partial Regex UsingDirective { get; }

    [GeneratedRegex(@"^\s*namespace\s+(?<name>[A-Za-z_][\w.]*)")]
    private static partial Regex NamespaceDeclaration { get; }

    [GeneratedRegex(@"(?<![\w.])[A-Za-z_]\w*(?:\.[A-Za-z_]\w*)+")]
    private static partial Regex QualifiedName { get; }

    [GeneratedRegex(
        @"(?<modifiers>(?:\b(?:public|internal|private|protected|static|sealed|abstract|partial|readonly|file)\s+)*)" +
        @"\b(?<kind>record\s+struct|record\s+class|record|class|struct|interface|enum)\s+(?!where\b)(?<name>[A-Za-z_]\w*)")]
    private static partial Regex TypeDeclaration { get; }

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRun { get; }

    private CSharpSourceFile(
        string relativePath,
        IReadOnlyList<string> sourceLines,
        IReadOnlyList<string> maskedLines,
        string? declaredNamespace,
        IReadOnlyList<NamespaceReference> references,
        IReadOnlyList<TypeDeclaration> types)
    {
        RelativePath = relativePath;
        SourceLines = sourceLines;
        MaskedLines = maskedLines;
        Namespace = declaredNamespace;
        References = references;
        Types = types;
    }

    /// <summary>Path relative to the repository root, using forward slashes.</summary>
    public string RelativePath { get; }

    /// <summary>Original lines, used only to quote violations.</summary>
    public IReadOnlyList<string> SourceLines { get; }

    /// <summary>Lines with comments and literal contents blanked out. Rules match against these.</summary>
    public IReadOnlyList<string> MaskedLines { get; }

    /// <summary>The declared namespace, or null when the file declares none.</summary>
    public string? Namespace { get; }

    public IReadOnlyList<NamespaceReference> References { get; }

    public IReadOnlyList<TypeDeclaration> Types { get; }

    public static CSharpSourceFile Parse(string relativePath, string source)
    {
        var sourceLines = source.Split('\n');
        var maskedText = CSharpMasker.Mask(source);
        var maskedLines = maskedText.Split('\n');

        var references = new List<NamespaceReference>();
        for (var index = 0; index < maskedLines.Length; index++)
        {
            var line = maskedLines[index];
            var lineNumber = index + 1;

            var directive = UsingDirective.Match(line);
            if (directive.Success)
            {
                var kind = directive.Groups["global"].Success ? ReferenceKind.GlobalUsing : ReferenceKind.Using;
                references.Add(new NamespaceReference(directive.Groups["target"].Value, lineNumber, kind));
                continue;
            }

            if (NamespaceDeclaration.IsMatch(line))
            {
                continue;
            }

            foreach (Match name in QualifiedName.Matches(line))
            {
                references.Add(new NamespaceReference(name.Value, lineNumber, ReferenceKind.Qualified));
            }
        }

        var types = TypeDeclaration.Matches(maskedText)
            .Select(match => new TypeDeclaration(
                WhitespaceRun.Replace(match.Groups["kind"].Value, " "),
                match.Groups["name"].Value,
                match.Groups["modifiers"].Value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries),
                ReadBaseList(maskedText, match.Index + match.Length),
                LineOf(maskedText, match.Index)))
            .ToList();

        var declaredNamespace = maskedLines
            .Select(line => NamespaceDeclaration.Match(line))
            .FirstOrDefault(match => match.Success)?
            .Groups["name"].Value;

        return new CSharpSourceFile(relativePath, sourceLines, maskedLines, declaredNamespace, references, types);
    }

    /// <summary>Formats a finding as <c>path:line: reason: original line</c>.</summary>
    public string Describe(int line, string reason) =>
        $"{RelativePath}:{line}: {reason}: {SourceLines[line - 1].Trim()}";

    /// <summary>Reads the text after a type name: skips generic parameters and a primary constructor, then the base list up to the body or terminator.</summary>
    private static string ReadBaseList(string code, int position)
    {
        var index = SkipWhitespace(code, position);
        if (index < code.Length && code[index] == '<')
        {
            index = SkipNested(code, index, '<', '>');
        }

        index = SkipWhitespace(code, index);
        if (index < code.Length && code[index] == '(')
        {
            index = SkipNested(code, index, '(', ')');
        }

        index = SkipWhitespace(code, index);
        if (index >= code.Length || code[index] != ':')
        {
            return string.Empty;
        }

        var start = index + 1;
        var end = start;
        while (end < code.Length && code[end] is not ('{' or ';'))
        {
            end++;
        }

        return WhitespaceRun.Replace(code[start..end], " ").Trim();
    }

    private static int SkipWhitespace(string code, int index)
    {
        while (index < code.Length && char.IsWhiteSpace(code[index]))
        {
            index++;
        }

        return index;
    }

    private static int SkipNested(string code, int index, char open, char close)
    {
        var depth = 0;
        for (var cursor = index; cursor < code.Length; cursor++)
        {
            if (code[cursor] == open)
            {
                depth++;
            }
            else if (code[cursor] == close && --depth == 0)
            {
                return cursor + 1;
            }
        }

        return code.Length;
    }

    private static int LineOf(string code, int index) => 1 + code.Take(index).Count(character => character == '\n');
}
