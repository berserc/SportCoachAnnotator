using SportCoachAnnotator.Services;

namespace SportCoachAnnotator;

/// <summary>
/// Android stub for IAudioRecorder.
/// TODO: Replace with full MediaRecorder implementation.
/// </summary>
public class AudioRecorder : IAudioRecorder
{
    private bool _isRecording;

    public bool IsRecording => _isRecording;

    public void StartRecording(string outputPath)
    {
        // Full implementation using Android MediaRecorder:
        //
        // var recorder = new Android.Media.MediaRecorder(Android.App.Application.Context);
        // recorder.SetAudioSource(Android.Media.AudioSource.Mic);
        // recorder.SetOutputFormat(Android.Media.OutputFormat.Mpeg4);
        // recorder.SetAudioEncoder(Android.Media.AudioEncoder.Aac);
        // recorder.SetOutputFile(outputPath);
        // recorder.Prepare();
        // recorder.Start();
        //
        // Requires RECORD_AUDIO permission declared in AndroidManifest.xml
        // and granted at runtime (see MainViewModel.StartRecording).

        _isRecording = true;
        System.Diagnostics.Debug.WriteLine($"[AudioRecorder.Android] StartRecording → {outputPath}");
    }

    public void StopRecording()
    {
        _isRecording = false;
        System.Diagnostics.Debug.WriteLine("[AudioRecorder.Android] StopRecording");
    }
}
