using Newtonsoft.Json;

namespace SportCoachAnnotator.Models;

public class ProjectSettings
{
    [JsonProperty("fps")]
    public int FPS { get; set; } = 30;

    [JsonProperty("outputWidth")]
    public int OutputWidth { get; set; } = 1920;

    [JsonProperty("outputHeight")]
    public int OutputHeight { get; set; } = 1080;
}
