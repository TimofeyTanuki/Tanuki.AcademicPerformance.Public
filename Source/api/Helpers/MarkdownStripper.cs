namespace Tanuki.AcademicPerformance.WebAPI.Helpers;

using System.Text.RegularExpressions;

public static partial class MarkdownStripper
{
    [GeneratedRegex(@"```[^\n]*\n?")]
    private static partial Regex CodeBlockRegex();

    [GeneratedRegex(@"`([^`\n]+)`")]
    private static partial Regex InlineCodeRegex();

    [GeneratedRegex(@"\[([^\]\n]+)\]\(([^)\n]+)\)")]
    private static partial Regex LinkRegex();

    [GeneratedRegex(@"(\*\*|__)([^\*\n_]+)\1")]
    private static partial Regex BoldRegex();

    [GeneratedRegex(@"(?<!\S)\*([^\*\n]+)\*(?!\S)")]
    private static partial Regex ItalicRegex();

    [GeneratedRegex(@"^(?:#{1,6}\s+|>\s?)", RegexOptions.Multiline)]
    private static partial Regex HeadingOrQuoteRegex();

    [GeneratedRegex(@"^\s*\|?[\s:\-]+\|[\s\|:\-]*$\n?", RegexOptions.Multiline)]
    private static partial Regex TableSeparatorRegex();

    [GeneratedRegex(@"^\s*\|\s*(.*?)\s*\|\s*$", RegexOptions.Multiline)]
    private static partial Regex TableRowEdgesRegex();

    [GeneratedRegex(@"\s*\|\s*")]
    private static partial Regex TablePipesRegex();

    public static string StripMarkdown(string? input)
    {
        if (string.IsNullOrEmpty(input))
            return string.Empty;

        string result = input.Replace("\r\n", "\n");
        result = CodeBlockRegex().Replace(result, string.Empty);
        result = InlineCodeRegex().Replace(result, "$1");
        result = LinkRegex().Replace(result, "$1 ($2)");
        result = BoldRegex().Replace(result, "$2");
        result = ItalicRegex().Replace(result, "$1");
        result = HeadingOrQuoteRegex().Replace(result, string.Empty);
        result = TableSeparatorRegex().Replace(result, string.Empty);
        result = TableRowEdgesRegex().Replace(result, "$1");
        result = TablePipesRegex().Replace(result, ", ");

        return result.Trim();
    }
}