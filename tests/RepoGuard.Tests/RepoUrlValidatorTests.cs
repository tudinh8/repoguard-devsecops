using RepoGuard.Api.Scanning;
using Xunit;

namespace RepoGuard.Tests;

public class RepoUrlValidatorTests
{
    [Theory]
    [InlineData("https://github.com/tudinh8/repoguard-devsecops")]
    [InlineData("https://github.com/tudinh8/repoguard-devsecops.git")]
    [InlineData("https://github.com/tudinh8/repoguard-devsecops/")]
    public void Accepts_valid_github_urls(string input)
    {
        Assert.True(RepoUrlValidator.TryValidate(input, out var url));
        Assert.Equal("https://github.com/tudinh8/repoguard-devsecops", url);
    }

    [Theory]
    [InlineData("")]
    [InlineData("http://github.com/a/b")]
    [InlineData("https://evil.com/a/b")]
    [InlineData("https://github.com.evil.com/a/b")]
    [InlineData("https://github.com/a/b; rm -rf /")]
    [InlineData("file:///etc/passwd")]
    [InlineData("https://github.com/../b")]
    [InlineData("--upload-pack=calc")]
    public void Rejects_invalid_or_dangerous_urls(string input)
    {
        Assert.False(RepoUrlValidator.TryValidate(input, out _));
    }
}