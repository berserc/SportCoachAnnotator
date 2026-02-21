using Newtonsoft.Json;

namespace SportCoachAnnotator.Models;

public class CoachProject
{
    [JsonProperty("id")]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    [JsonProperty("name")]
    public string Name { get; set; } = "New Project";

    [JsonProperty("videoPath")]
    public string VideoPath { get; set; } = string.Empty;

    [JsonProperty("strokes")]
    public List<Stroke> Strokes { get; set; } = new();

    [JsonProperty("segments")]
    public List<Segment> Segments { get; set; } = new();

    [JsonProperty("voiceovers")]
    public List<VoiceoverEntry> Voiceovers { get; set; } = new();

    [JsonProperty("settings")]
    public ProjectSettings Settings { get; set; } = new();

    [JsonProperty("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [JsonProperty("modifiedAt")]
    public DateTime ModifiedAt { get; set; } = DateTime.UtcNow;
}
