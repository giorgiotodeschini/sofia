namespace Architecture.Tests.Support;

/// <summary>
/// Blanks out comments and the contents of string and character literals so that rules only see code.
/// Line breaks are preserved, so line numbers stay valid. Interpolation holes inside <c>$"..."</c> are blanked
/// together with the rest of the literal.
/// </summary>
internal static class CSharpMasker
{
    public static string Mask(string source)
    {
        var masked = source.ToCharArray();
        var index = 0;

        while (index < source.Length)
        {
            var end = TokenEnd(source, index);
            if (end == index)
            {
                index++;
                continue;
            }

            Blank(masked, index, end);
            index = end;
        }

        return new string(masked);
    }

    /// <summary>Returns the end of the comment or literal starting at <paramref name="start"/>, or <paramref name="start"/> when none starts there.</summary>
    private static int TokenEnd(string source, int start)
    {
        var current = source[start];
        var next = start + 1 < source.Length ? source[start + 1] : '\0';

        if (current == '/' && next == '/')
        {
            var newline = source.IndexOf('\n', start);
            return newline < 0 ? source.Length : newline;
        }

        if (current == '/' && next == '*')
        {
            var close = source.IndexOf("*/", start + 2, StringComparison.Ordinal);
            return close < 0 ? source.Length : close + 2;
        }

        if (current == '"')
        {
            if (IsRawStringStart(source, start))
            {
                return RawStringEnd(source, start);
            }

            return IsVerbatimStart(source, start) ? VerbatimStringEnd(source, start) : StringEnd(source, start);
        }

        if (current == '\'')
        {
            return QuotedEnd(source, start, '\'');
        }

        return start;
    }

    private static bool IsRawStringStart(string source, int start) =>
        start + 2 < source.Length && source[start + 1] == '"' && source[start + 2] == '"';

    private static bool IsVerbatimStart(string source, int start) =>
        start > 0 && (source[start - 1] == '@' || (source[start - 1] == '$' && start > 1 && source[start - 2] == '@'));

    private static int RawStringEnd(string source, int start)
    {
        var quotes = 0;
        while (start + quotes < source.Length && source[start + quotes] == '"')
        {
            quotes++;
        }

        var closing = new string('"', quotes);
        var close = source.IndexOf(closing, start + quotes, StringComparison.Ordinal);
        return close < 0 ? source.Length : close + quotes;
    }

    private static int VerbatimStringEnd(string source, int start)
    {
        var index = start + 1;
        while (index < source.Length)
        {
            if (source[index] == '"')
            {
                if (index + 1 < source.Length && source[index + 1] == '"')
                {
                    index += 2;
                    continue;
                }

                return index + 1;
            }

            index++;
        }

        return source.Length;
    }

    private static int StringEnd(string source, int start) => QuotedEnd(source, start, '"');

    /// <summary>Ends a non-verbatim literal at its closing quote. Escapes are skipped; an unterminated literal ends at the line break.</summary>
    private static int QuotedEnd(string source, int start, char quote)
    {
        var index = start + 1;
        while (index < source.Length)
        {
            var character = source[index];
            if (character == '\\')
            {
                index += 2;
                continue;
            }

            if (character == quote)
            {
                return index + 1;
            }

            if (character == '\n')
            {
                return index;
            }

            index++;
        }

        return source.Length;
    }

    private static void Blank(char[] masked, int from, int to)
    {
        for (var index = from; index < to; index++)
        {
            if (masked[index] is not ('\n' or '\r'))
            {
                masked[index] = ' ';
            }
        }
    }
}
