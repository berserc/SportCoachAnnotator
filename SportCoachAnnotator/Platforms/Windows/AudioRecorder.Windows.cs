using SportCoachAnnotator.Services;

namespace SportCoachAnnotator;

/// <summary>
/// Windows stub for IAudioRecorder.
/// TODO: Implement using WinRT MediaCapture or NAudio.
/// </summary>
public class AudioRecorder : IAudioRecorder
{
    private bool _isRecording;

    public bool IsRecording => _isRecording;

    public void StartRecording(string outputPath)
    {
        // TODO: Implement Windows audio recording using WinRT:
        //
        // var mediaCapture = new Windows.Media.Capture.MediaCapture();
        // await mediaCapture.InitializeAsync();
        // var file = await StorageFile.GetFileFromPathAsync(outputPath);
        // await mediaCapture.StartRecordToStorageFileAsync(profile, file);
        //
        // Or use NAudio (NuGet: NAudio) for simpler WAV capture.

        _isRecording = true;
        System.Diagnostics.Debug.WriteLine($"[AudioRecorder.Windows] StartRecording → {outputPath}");
    }

    public void StopRecording()
    {
        _isRecording = false;
        System.Diagnostics.Debug.WriteLine("[AudioRecorder.Windows] StopRecording");
    }
}
