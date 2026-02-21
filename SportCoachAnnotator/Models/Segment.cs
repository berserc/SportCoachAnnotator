using Newtonsoft.Json;

namespace SportCoachAnnotator.Models;

public class Segment
{
    [JsonProperty("id")]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    /// <summary>Trim in-point in source video milliseconds</summary>
    [JsonProperty("inMs")]
    public double InMs { get; set; }

    /// <summary>Trim out-point in source video milliseconds</summary>
    [JsonProperty("outMs")]
    public double OutMs { get; set; }

    [JsonProperty("label")]
    public string Label { get; set; } = string.Empty;

    [JsonIgnore]
    public double DurationMs => OutMs - InMs;

    public override string ToString() => $"{Label} [{TimeSpan.FromMilliseconds(InMs):mm\\:ss} - {TimeSpan.FromMilliseconds(OutMs):mm\\:ss}]";
}
