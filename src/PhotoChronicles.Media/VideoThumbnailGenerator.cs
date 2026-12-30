using System.Diagnostics;
using System.Globalization;
using PhotoChronicles.Core.Models;

namespace PhotoChronicles.Media;

/// <summary>Takes a frame from the middle of a video with FFmpeg. Without FFmpeg videos have no thumbnail.</summary>
public sealed class VideoThumbnailGenerator : IThumbnailGenerator
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    private readonly string? _ffmpeg = FindTool("ffmpeg");
    private readonly string? _ffprobe = FindTool("ffprobe");

    public MediaKind Kind => MediaKind.Video;

    /// <summary>False when FFmpeg is neither next to the app nor in PATH.</summary>
    public bool IsAvailable => _ffmpeg is not null && _ffprobe is not null;

    public async Task<bool> TryCreateAsync(
        string sourcePath, string targetPath, int size, CancellationToken cancellationToken)
    {
        if (_ffmpeg is null || _ffprobe is null)
        {
            return false;
        }

        var (isRead, output) = await RunAsync(
            _ffprobe,
            ["-v", "error", "-show_entries", "format=duration", "-of", "default=noprint_wrappers=1:nokey=1", sourcePath],
            cancellationToken);
        if (!isRead)
        {
            return false;
        }

        var middle = double.TryParse(output, CultureInfo.InvariantCulture, out var seconds) ? seconds / 2 : 0;
        var (isCreated, _) = await RunAsync(
            _ffmpeg,
            [
                "-nostdin", "-v", "error", "-y",
                "-ss", middle.ToString("0.###", CultureInfo.InvariantCulture),
                "-i", sourcePath,
                "-frames:v", "1",
                "-vf", $"scale={size}:{size}:force_original_aspect_ratio=decrease",
                "-f", "image2", "-c:v", "mjpeg", "-q:v", "4",
                targetPath,
            ],
            cancellationToken);
        return isCreated && File.Exists(targetPath);
    }

    private static async Task<(bool Success, string Output)> RunAsync(
        string tool, IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo(tool, arguments)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            },
        };
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(Timeout);

        process.Start();
        try
        {
            // Both streams are drained, because a full pipe would block the tool.
            var output = process.StandardOutput.ReadToEndAsync(timeout.Token);
            var errors = process.StandardError.ReadToEndAsync(timeout.Token);
            await Task.WhenAll(output, errors, process.WaitForExitAsync(timeout.Token));
            return (process.ExitCode == 0, (await output).Trim());
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            cancellationToken.ThrowIfCancellationRequested();
            return (false, string.Empty);
        }
    }

    private static string? FindTool(string name)
    {
        var fileName = OperatingSystem.IsWindows() ? name + ".exe" : name;
        // A single-file app unpacks itself elsewhere, so its base folder is not where the user put the program.
        var programFolder = Path.GetDirectoryName(Environment.ProcessPath) ?? AppContext.BaseDirectory;
        var folders = (Environment.GetEnvironmentVariable("PATH") ?? string.Empty)
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Prepend(programFolder);
        return folders.Select(folder => Path.Combine(folder, fileName)).FirstOrDefault(File.Exists);
    }
}
