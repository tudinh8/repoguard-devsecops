using System.Diagnostics;
using System.Text.Json;

namespace RepoGuard.Api.Scanning;

public record ScanRequest(string? RepoUrl);
public record Finding(string RuleId, string File, int Line, string Commit);
public record ScanResult(string Repo, int FindingCount, IReadOnlyList<Finding> Findings);

public class ScanService
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(90);

    public async Task<ScanResult> ScanAsync(string repoUrl, CancellationToken ct)
    {
        var workDir = Path.Combine(Path.GetTempPath(), "repoguard-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workDir);
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(Timeout);

            var repoDir = Path.Combine(workDir, "repo");
            var reportPath = Path.Combine(workDir, "report.json");

            await RunAsync("git",
                ["clone", "--quiet", "--depth", "50", "--no-tags", "--", repoUrl, repoDir], cts.Token);

            await RunAsync("gitleaks",
                ["git", "--no-banner", "--redact", "--exit-code", "0",
                 "--report-format", "json", "--report-path", reportPath, repoDir], cts.Token);

            var findings = new List<Finding>();
            if (File.Exists(reportPath))
            {
                using var doc = JsonDocument.Parse(await File.ReadAllTextAsync(reportPath, cts.Token));
                foreach (var item in doc.RootElement.EnumerateArray())
                {
                    var commit = item.GetProperty("Commit").GetString() ?? "";
                    findings.Add(new Finding(
                        item.GetProperty("RuleID").GetString() ?? "",
                        item.GetProperty("File").GetString() ?? "",
                        item.GetProperty("StartLine").GetInt32(),
                        commit.Length > 8 ? commit[..8] : commit));
                }
            }
            return new ScanResult(repoUrl, findings.Count, findings);
        }
        finally
        {
            SafeDelete(workDir);
        }
    }

    private static async Task RunAsync(string fileName, string[] args, CancellationToken ct)
    {
        var psi = new ProcessStartInfo(fileName)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        foreach (var arg in args) psi.ArgumentList.Add(arg);
        psi.Environment["GIT_TERMINAL_PROMPT"] = "0";

        using var process = Process.Start(psi)
            ?? throw new InvalidOperationException($"Cannot start {fileName}");
        var stdout = process.StandardOutput.ReadToEndAsync(ct);
        var stderr = process.StandardError.ReadToEndAsync(ct);
        try
        {
            await process.WaitForExitAsync(ct);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw;
        }
        await Task.WhenAll(stdout, stderr);
        if (process.ExitCode != 0)
            throw new InvalidOperationException($"{fileName} exited with code {process.ExitCode}");
    }

    private static void SafeDelete(string path)
    {
        try
        {
            foreach (var file in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories))
                File.SetAttributes(file, FileAttributes.Normal);
            Directory.Delete(path, true);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}