namespace Architecture.Tests.Support;

/// <summary>Segment-aware comparisons on dotted namespace names.</summary>
internal static class NamespaceNames
{
    /// <summary>True when <paramref name="name"/> is <paramref name="prefix"/> or a namespace nested under it. <c>Npgsql.X</c> is within <c>Npgsql</c>; <c>NpgsqlFoo</c> is not.</summary>
    public static bool IsWithin(string name, string prefix) =>
        name == prefix || name.StartsWith(prefix + ".", StringComparison.Ordinal);

    public static string FirstSegment(string name)
    {
        var dot = name.IndexOf('.', StringComparison.Ordinal);
        return dot < 0 ? name : name[..dot];
    }
}
