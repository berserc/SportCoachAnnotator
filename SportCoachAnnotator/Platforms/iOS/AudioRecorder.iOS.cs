using SportCoachAnnotator.Services;

namespace SportCoachAnnotator;

/// <summary>
/// iOS stub for IAudioRecorder.
/// TODO: Replace with full AVAudioRecorder implementation.
/// </summary>
public class AudioRecorder : IAudioRecorder
{
    private bool _isRecording;

    public bool IsRecording => _isRecording;

    public void StartRecording(string outputPath)
    {
        // Full implementation using iOS AVAudioRecorder:
        //
        // var session = AVFoundation.AVAudioSession.SharedInstance();
        // session.SetCategory(AVFoundation.AVAudioSessionCategory.Record);
        // session.SetActive(true);
        //
        // var url = Foundation.NSUrl.FromFilename(outputPath);
        // var settings = new AVFoundation.AudioSettings
        // {
        //     Format = AudioToolbox.AudioFormatType.MPEG4AAC,
        //     SampleRate = 44100,
        //     NumberChannels = 1,
        //     AudioQuality = AVFoundation.AVAudioQuality.High
        // };
        // _recorder = AVFoundation.AVAudioRecorder.ToUrl(url, settings, out _);
        // _recorder?.PrepareToRecord();
        // _recorder?.Record();
        //
        // Requires NSMicrophoneUsageDescription in Info.plist.

        _isRecording = true;
        System.Diagnostics.Debug.WriteLine($"[AudioRecorder.iOS] StartRecording → {outputPath}");
    }

    public void StopRecording()
    {
        _isRecording = false;
        System.Diagnostics.Debug.WriteLine("[AudioRecorder.iOS] StopRecording");
    }
}
