using RepoGuard.Api.Scanning;                          // THÊM 1

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddSingleton<ScanService>();          // THÊM 2

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

// THÊM 3: endpoint quét repo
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
});

app.Run();