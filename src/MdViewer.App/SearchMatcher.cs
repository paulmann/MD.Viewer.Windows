using System.Text.RegularExpressions;

namespace MdViewer.App;

/// <summary>Options for literal and regular-expression search.</summary>
public sealed record SearchOptions(bool CaseSensitive = false, bool WholeWord = false, bool Regex = false)
{
    public static SearchOptions Default { get; } = new();
}

public readonly record struct SearchMatch(int Start, int Length)
{
    public int End => Start + Length;
}

/// <summary>Shared matching engine for the find bar, replace dialog and rendered search.</summary>
public static class SearchMatcher
{
    private static readonly TimeSpan Timeout = TimeSpan.FromMilliseconds(250);

    public static List<SearchMatch> FindAll(string text, string query, SearchOptions? options = null)
    {
        options ??= SearchOptions.Default;
        var matches = new List<SearchMatch>();
        if (string.IsNullOrEmpty(query) || text.Length == 0)
        {
            return matches;
        }

        if (options.Regex)
        {
            Regex regex;
            try
            {
                var regexOptions = RegexOptions.CultureInvariant;
                if (!options.CaseSensitive)
                {
                    regexOptions |= RegexOptions.IgnoreCase;
                }

                regex = new Regex(query, regexOptions, Timeout);
            }
            catch (ArgumentException)
            {
                return matches;
            }

            try
            {
                foreach (Match match in regex.Matches(text))
                {
                    if (match.Length == 0)
                    {
                        continue;
                    }

                    if (options.WholeWord && !IsWholeWord(text, match.Index, match.Length))
                    {
                        continue;
                    }

                    matches.Add(new SearchMatch(match.Index, match.Length));
                }
            }
            catch (RegexMatchTimeoutException)
            {
                // A pathological pattern stops searching instead of freezing the window.
            }

            return matches;
        }

        StringComparison comparison = options.CaseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        int index = 0;
        while (index <= text.Length - query.Length)
        {
            int found = text.IndexOf(query, index, comparison);
            if (found < 0)
            {
                break;
            }

            if (!options.WholeWord || IsWholeWord(text, found, query.Length))
            {
                matches.Add(new SearchMatch(found, query.Length));
            }

            index = found + Math.Max(1, query.Length);
        }

        return matches;
    }

    /// <summary>True when the whole candidate matches the query under the given options.</summary>
    public static bool Matches(string candidate, string query, SearchOptions? options = null)
    {
        options ??= SearchOptions.Default;
        if (query.Length == 0)
        {
            return false;
        }

        if (options.Regex)
        {
            try
            {
                var regexOptions = RegexOptions.CultureInvariant;
                if (!options.CaseSensitive)
                {
                    regexOptions |= RegexOptions.IgnoreCase;
                }

                var regex = new Regex("^(?:" + query + ")$", regexOptions, Timeout);
                return regex.IsMatch(candidate);
            }
            catch (Exception)
            {
                return false;
            }
        }

        StringComparison comparison = options.CaseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        return string.Equals(candidate, query, comparison);
    }

    public static bool IsValidRegex(string query)
    {
        try
        {
            _ = new Regex(query, RegexOptions.CultureInvariant, Timeout);
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private static bool IsWholeWord(string text, int start, int length)
    {
        static bool WordChar(char c) => char.IsLetterOrDigit(c) || c == '_';
        if (start > 0 && WordChar(text[start - 1]))
        {
            return false;
        }

        int end = start + length;
        return end >= text.Length || !WordChar(text[end]);
    }
}
