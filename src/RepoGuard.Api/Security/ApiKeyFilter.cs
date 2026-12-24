using System.Security.Cryptography;
using System.Text;

namespace RepoGuard.Api.Security;

public class ApiKeyFilter(IConfiguration configuration) : IEndpointFilter
{
	public const string HeaderName = "X-Api-Key";

	public async ValueTask<object?> InvokeAsync(
		EndpointFilterInvocationContext context, EndpointFilterDelegate next)
	{
		var expected = configuration["RepoGuard:ApiKey"];
		if (string.IsNullOrWhiteSpace(expected))
			return Results.Problem("API key chưa được cấu hình.",
				statusCode: StatusCodes.Status503ServiceUnavailable);

		var provided = context.HttpContext.Request.Headers[HeaderName].ToString();
		if (!IsMatch(provided, expected))
			return Results.Unauthorized();

		return await next(context);
	}

	public static bool IsMatch(string provided, string expected)
	{
		var a = SHA256.HashData(Encoding.UTF8.GetBytes(provided));
		var b = SHA256.HashData(Encoding.UTF8.GetBytes(expected));
		return CryptographicOperations.FixedTimeEquals(a, b);
	}
}