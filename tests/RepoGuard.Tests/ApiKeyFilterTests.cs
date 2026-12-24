using RepoGuard.Api.Security;
using Xunit;

namespace RepoGuard.Tests;

public class ApiKeyFilterTests
{
	[Fact]
	public void Correct_key_matches()
	{
		Assert.True(ApiKeyFilter.IsMatch("abc123", "abc123"));
	}

	[Theory]
	[InlineData("")]
	[InlineData("abc124")]
	[InlineData("abc1234")]
	[InlineData("ABC123")]
	public void Wrong_key_does_not_match(string provided)
	{
		Assert.False(ApiKeyFilter.IsMatch(provided, "abc123"));
	}
}