using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

namespace MdViewer.App;

/// <summary>
/// W11: folder search engine. Skips binary and oversized files, honours the file
/// filter, stops at the result/time limit and cooperates with cancellation.
/// </summary>
public static class FindInFiles
{
    private static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(1);

    public static FindInFilesResult Search(FindInFilesOptions options, CancellationToken cancel = default)
    {
        var result = new FindInFilesResult();
        if (string.IsNullOrWhiteSpace(options.Root)
            || !Directory.Exists(options.Root)
            || string.IsNullOrEmpty(options.Query))
        {
            return result;
        }

        var searchOptions = new SearchOptions(options.CaseSensitive, options.WholeWord, options.Regex);
        if (options.Regex && !SearchMatcher.IsValidRegex(options.Query))
        {
            return result;
        }

        string[]? patterns = string.IsNullOrWhiteSpace(options.FilePattern)
            ? null
            : options.FilePattern.Split([';', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        var clock = Stopwatch.StartNew();
        IEnumerable<string> files;
        try
        {
            files = Directory.EnumerateFiles(options.Root, "*", SearchOption.AllDirectories);
        }
        catch
        {
            return result;
        }

        try
        {
            foreach (string file in files)
            {
                if (cancel.IsCancellationRequested)
                {
                    result.Canceled = true;
                    break;
                }

                if (clock.ElapsedMilliseconds > options.MaxTimeMs)
                {
                    result.Truncated = true;
                    break;
                }

                if (patterns is not null && !patterns.Any(p => MatchPattern(Path.GetFileName(file), p)))
                {
                    continue;
                }

                byte[] bytes;
                try
                {
                    var info = new FileInfo(file);
                    if (!info.Exists || info.Length > options.MaxFileBytes)
                    {
                        continue;
                    }

                    bytes = File.ReadAllBytes(file);
                }
                catch
                {
                    continue;
                }

                if (IsBinary(bytes))
                {
                    continue;
                }

                string text;
                try
                {
                    text = Encoding.UTF8.GetString(bytes);
                }
                catch
                {
                    continue;
                }

                result.FilesScanned++;
                string[] lines = text.Split('\n');
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i].TrimEnd('\r');
                    foreach (SearchMatch match in SearchMatcher.FindAll(line, options.Query, searchOptions))
                    {
                        result.Hits.Add(new FindInFilesHit(file, i + 1, match.Start + 1, line.Trim()));
                        if (result.Hits.Count >= options.MaxResults)
                        {
                            result.Truncated = true;
                            return result;
                        }
                    }
                }
            }
        }
        catch (IOException)
        {
            result.Truncated = true;
        }

        return result;
    }

    private static bool IsBinary(byte[] bytes)
    {
        int limit = Math.Min(bytes.Length, 4096);
        for (int i = 0; i < limit; i++)
        {
            if (bytes[i] == 0)
            {
                return true;
            }
        }

        return false;
    }

    private static bool MatchPattern(string fileName, string pattern)
    {
        if (pattern.Contains('*') || pattern.Contains('?'))
        {
            string regex = "^" + Regex.Escape(pattern).Replace("\\*", ".*").Replace("\\?", ".") + "$";
            return Regex.IsMatch(fileName, regex, RegexOptions.IgnoreCase, RegexTimeout);
        }

        return fileName.EndsWith(pattern, StringComparison.OrdinalIgnoreCase)
            || string.Equals(fileName, pattern, StringComparison.OrdinalIgnoreCase);
    }
}

public sealed record FindInFilesOptions(
    string Root,
    string Query,
    bool CaseSensitive = false,
    bool WholeWord = false,
    bool Regex = false,
    string? FilePattern = null,
    int MaxResults = 500,
    int MaxFileBytes = 2_000_000,
    int MaxTimeMs = 5000);

public sealed record FindInFilesHit(string Path, int Line, int Column, string Text);

public sealed class FindInFilesResult
{
    public List<FindInFilesHit> Hits { get; } = [];

    public bool Truncated { get; set; }

    public bool Canceled { get; set; }

    public int FilesScanned { get; set; }
}
