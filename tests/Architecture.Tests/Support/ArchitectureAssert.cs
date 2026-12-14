namespace Architecture.Tests.Support;

/// <summary>Fails a rule test with every violation listed, one per line.</summary>
internal static class ArchitectureAssert
{
    public static void NoViolations(string rule, IReadOnlyCollection<string> violations) =>
        Assert.True(violations.Count == 0, $"{rule}:\n{string.Join("\n", violations)}");
}
