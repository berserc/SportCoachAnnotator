namespace SportCoachAnnotator.Models;

public class VideoInfo
{
    public int Width { get; set; }
    public int Height { get; set; }

    /// <summary>Total duration in milliseconds</summary>
    public double DurationMs { get; set; }
}
