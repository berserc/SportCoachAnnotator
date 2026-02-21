using Newtonsoft.Json;

namespace SportCoachAnnotator.Models;

public class Stroke
{
    [JsonProperty("id")]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    /// <summary>Red component 0..1</summary>
    [JsonProperty("r")]
    public float R { get; set; } = 1f;

    /// <summary>Green component 0..1</summary>
    [JsonProperty("g")]
    public float G { get; set; } = 0f;

    /// <summary>Blue component 0..1</summary>
    [JsonProperty("b")]
    public float B { get; set; } = 0f;

    /// <summary>Alpha component 0..1</summary>
    [JsonProperty("a")]
    public float A { get; set; } = 1f;

    [JsonProperty("thickness")]
    public float Thickness { get; set; } = 3f;

    /// <summary>Normalized points (X and Y in 0..1 range relative to canvas size)</summary>
    [JsonProperty("points")]
    public List<StrokePoint> Points { get; set; } = new();

    /// <summary>Source video timestamp in milliseconds when this stroke was drawn</summary>
    [JsonProperty("timeMs")]
    public double TimeMs { get; set; }
}

public class StrokePoint
{
    [JsonProperty("x")]
    public float X { get; set; }

    [JsonProperty("y")]
    public float Y { get; set; }

    public StrokePoint() { }

    public StrokePoint(float x, float y)
    {
        X = x;
        Y = y;
    }
}
