using SportCoachAnnotator.Models;
using System.Diagnostics;
using System.Text.RegularExpressions;

namespace SportCoachAnnotator.Services;

public class FFmpegService : IFFmpegService
{
    public async Task<bool> RunFFmpegAsync(string arguments)
    {
#if ANDROID || IOS
        // TODO: Integrate FFmpegKit for Android/iOS.
        // Example (with FFmpegKit NuGet):
        //   var session = await FFmpegKit.ExecuteAsync(arguments);
        //   return ReturnCode.IsValueSuccess(session.GetReturnCode());
        await Task.CompletedTask;
        throw new NotSupportedException(
            "FFmpeg execution is not yet implemented on this platform. " +
            "Integrate the FFmpegKit NuGet package to enable mobile export.");
#else
        return await RunProcessAsync("ffmpeg", arguments);
#endif
    }

    public async Task<VideoInfo?> GetVideoInfoAsync(string path)
    {
#if ANDROID || IOS
        // TODO: Use FFmpegKit MediaInformation API.
        await Task.CompletedTask;
        return new VideoInfo { Width = 1920, Height = 1080, DurationMs = 0 };
#else
        var output = await RunProcessAndGetOutputAsync(
            "ffprobe",
            $"-v quiet -print_format json -show_streams \"{path}\"");
        return ParseVideoInfo(output);
#endif
    }

    // ── Helpers (desktop only) ────────────────────────────────────────────────

    private static async Task<bool> RunProcessAsync(string executable, string arguments)
    {
        var tcs = new TaskCompletionSource<int>();
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = executable,
                Arguments = arguments,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            },
            EnableRaisingEvents = true
        };
        process.Exited += (_, _) => tcs.TrySetResult(process.ExitCode);
        process.Start();
        await tcs.Task;
        return tcs.Task.Result == 0;
    }

    private static async Task<string> RunProcessAndGetOutputAsync(string executable, string arguments)
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = executable,
                Arguments = arguments,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            }
        };
        process.Start();
        var output = await process.StandardOutput.ReadToEndAsync();
        await process.WaitForExitAsync();
        return output;
    }

    private static VideoInfo? ParseVideoInfo(string ffprobeJson)
    {
        try
        {
            var widthMatch = Regex.Match(ffprobeJson, "\"width\":\\s*(\\d+)");
            var heightMatch = Regex.Match(ffprobeJson, "\"height\":\\s*(\\d+)");
            var durationMatch = Regex.Match(ffprobeJson, "\"duration\":\\s*\"([\\d.]+)\"");

            if (widthMatch.Success && heightMatch.Success)
            {
                return new VideoInfo
                {
                    Width = int.Parse(widthMatch.Groups[1].Value),
                    Height = int.Parse(heightMatch.Groups[1].Value),
                    DurationMs = durationMatch.Success
                        ? double.Parse(durationMatch.Groups[1].Value,
                            System.Globalization.CultureInfo.InvariantCulture) * 1000.0
                        : 0
                };
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"ParseVideoInfo error: {ex.Message}");
        }
        return null;
    }
}
