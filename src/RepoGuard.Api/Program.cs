using System.Threading.RateLimiting;
using RepoGuard.Api.Scanning;
using RepoGuard.Api.Security;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddSingleton<ScanService>();
// Đọc cấu hình Rate limit từ appsettings.json và bên dưới là cấu hình Rate limit
var rateLimitPerMinute = builder.Configuration.GetValue<int>("RepoGuard:RateLimitPerMinute", 5);
builder.Services.AddRateLimiter(options => 
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("scan", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = rateLimitPerMinute,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});

var app = builder.Build();
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["Cross-Origin-Resource-Policy"] = "same-origin";
    context.Response.Headers["Cache-Control"] = "no-store";
    await next();
});

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseRateLimiter();

app.MapPost("/api/scans", async (ScanRequest request, ScanService scanner, CancellationToken ct) =>
{
    if (!RepoUrlValidator.TryValidate(request.RepoUrl, out var repoUrl))
        return Results.BadRequest(new { error = "Chỉ chấp nhận URL repo GitHub public dạng https://github.com/<owner>/<repo>" });

    try
    {
        return Results.Ok(await scanner.ScanAsync(repoUrl, ct));
    }
    catch (OperationCanceledException)
    {
        return Results.StatusCode(StatusCodes.Status504GatewayTimeout);
    }
    catch (InvalidOperationException)
    {
        return Results.Problem("Không quét được repo (không tồn tại, là private hoặc công cụ lỗi).", statusCode: 502);
    }
})
.AddEndpointFilter<ApiKeyFilter>()
.RequireRateLimiting("scan");

app.Run();