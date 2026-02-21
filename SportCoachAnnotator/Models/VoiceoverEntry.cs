using Newtonsoft.Json;

namespace SportCoachAnnotator.Models;

public class VoiceoverEntry
{
    [JsonProperty("id")]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    /// <summary>Absolute path to the recorded audio file</summary>
    [JsonProperty("filePath")]
    public string FilePath { get; set; } = string.Empty;

    /// <summary>Source video time (ms) at which this voiceover starts playing</summary>
    [JsonProperty("startMs")]
    public double StartMs { get; set; }

    [JsonProperty("label")]
    public string Label { get; set; } = string.Empty;

    public override string ToString() => $"{Label} @ {TimeSpan.FromMilliseconds(StartMs):mm\\:ss}";
}
