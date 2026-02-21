namespace SportCoachAnnotator.Services;

public interface IAudioRecorder
{
    bool IsRecording { get; }
    void StartRecording(string outputPath);
    void StopRecording();
}
