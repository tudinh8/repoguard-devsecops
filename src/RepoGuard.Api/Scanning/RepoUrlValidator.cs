using System.Text.RegularExpressions;

namespace RepoGuard.Api.Scanning;

public static partial class RepoUrlValidator
{
    [GeneratedRegex(@"^https://github\.com/[A-Za-z0-9_.-]{1,100}/[A-Za-z0-9_.-]{1,100}$")]
    private static partial Regex GitHubRepoPattern();

    public static bool TryValidate(string? input, out string repoUrl)
    {
        repoUrl = string.Empty;
        if (string.IsNullOrWhiteSpace(input)) return false;

        var candidate = input.Trim().TrimEnd('/');
        if (candidate.EndsWith(".git", StringComparison.OrdinalIgnoreCase))
            candidate = candidate[..^4];

        if (!GitHubRepoPattern().IsMatch(candidate)) return false;

        // chặn tên chỉ gồm dấu chấm, ví dụ ".." hoặc "."
        foreach (var segment in candidate.Split('/')[^2..])
            if (segment.All(c => c == '.')) return false;

        repoUrl = candidate;
        return true;
    }
}