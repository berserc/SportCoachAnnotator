using SportCoachAnnotator.Models;

namespace SportCoachAnnotator.Services;

public interface IFFmpegService
{
    /// <summary>Run an FFmpeg command with the given arguments. Returns true on success.</summary>
    Task<bool> RunFFmpegAsync(string arguments);

    /// <summary>Probe a video file and return its metadata.</summary>
    Task<VideoInfo?> GetVideoInfoAsync(string path);
}
