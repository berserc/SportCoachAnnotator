using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SportCoachAnnotator.Models;
using SportCoachAnnotator.Services;

namespace SportCoachAnnotator.ViewModels;

public partial class MainViewModel : BaseViewModel
{
    private readonly IProjectService _projectService;
    private readonly IExportService _exportService;
    private readonly IAudioRecorder _audioRecorder;

    // ── Observable properties ─────────────────────────────────────────────────

    [ObservableProperty] bool isDrawMode;
    [ObservableProperty] double currentTimeMs;
    [ObservableProperty] double durationMs = 1;
    [ObservableProperty] double sliderValue;
    [ObservableProperty] string statusText = "Ready — load a video to begin.";
    [ObservableProperty] bool isExporting;
    [ObservableProperty] string? videoPath;
    [ObservableProperty] bool isPlaying;
    [ObservableProperty] string timeDisplay = "00:00 / 00:00";

    // Drawing colour/thickness
    [ObservableProperty] double strokeR = 1.0;
    [ObservableProperty] double strokeG = 0.0;
    [ObservableProperty] double strokeB = 0.0;
    [ObservableProperty] double strokeAlpha = 1.0;
    [ObservableProperty] float strokeThickness = 4f;

    // Segment in/out staging
    [ObservableProperty] double inPointMs;
    [ObservableProperty] double outPointMs;
    [ObservableProperty] string inPointDisplay = "--:--";
    [ObservableProperty] string outPointDisplay = "--:--";

    // Collections
    public ObservableCollection<Stroke> Strokes { get; } = new();
    public ObservableCollection<Segment> Segments { get; } = new();
    public ObservableCollection<VoiceoverEntry> Voiceovers { get; } = new();

    // Undo / redo stacks
    private readonly Stack<Stroke> _undoStack = new();
    private readonly Stack<Stroke> _redoStack = new();

    private Stroke? _currentStroke;
    private CoachProject _project = new();
    private string? _pendingVoiceoverPath;

    // ── Events consumed by the View ───────────────────────────────────────────

    public event EventHandler? RedrawRequested;
    public event EventHandler? PlayRequested;
    public event EventHandler? PauseRequested;
    public event EventHandler<double>? SeekRequested;
    public event EventHandler<string>? VideoSourceChanged;

    // ── Constructor ───────────────────────────────────────────────────────────

    public MainViewModel(
        IProjectService projectService,
        IExportService exportService,
        IAudioRecorder audioRecorder)
    {
        _projectService = projectService;
        _exportService = exportService;
        _audioRecorder = audioRecorder;
    }

    // ── Property change reactions ─────────────────────────────────────────────

    partial void OnCurrentTimeMsChanged(double value)
    {
        if (DurationMs > 0)
            SliderValue = value / DurationMs;
        UpdateTimeDisplay();
    }

    partial void OnDurationMsChanged(double value) => UpdateTimeDisplay();

    partial void OnInPointMsChanged(double value) =>
        InPointDisplay = FormatMs(value);

    partial void OnOutPointMsChanged(double value) =>
        OutPointDisplay = FormatMs(value);

    private void UpdateTimeDisplay() =>
        TimeDisplay = $"{FormatMs(CurrentTimeMs)} / {FormatMs(DurationMs)}";

    // ── Commands ──────────────────────────────────────────────────────────────

    [RelayCommand]
    async Task LoadVideo()
    {
        var result = await FilePicker.Default.PickAsync(new PickOptions
        {
            PickerTitle = "Select a video to annotate",
            FileTypes = FilePickerFileType.Videos
        });

        if (result is null) return;

        VideoPath = result.FullPath;
        _project.VideoPath = result.FullPath;
        VideoSourceChanged?.Invoke(this, result.FullPath);

        Strokes.Clear();
        _undoStack.Clear();
        _redoStack.Clear();
        Segments.Clear();
        Voiceovers.Clear();

        StatusText = $"Loaded: {result.FileName}";
    }

    [RelayCommand]
    void TogglePlayPause()
    {
        if (IsPlaying)
        {
            IsPlaying = false;
            PauseRequested?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            IsPlaying = true;
            PlayRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    [RelayCommand]
    void ToggleDrawMode()
    {
        IsDrawMode = !IsDrawMode;
        StatusText = IsDrawMode ? "Draw mode ON — touch the video to annotate." : "Draw mode OFF.";
    }

    [RelayCommand]
    void Undo()
    {
        if (_undoStack.Count == 0) return;
        var stroke = _undoStack.Pop();
        Strokes.Remove(stroke);
        _redoStack.Push(stroke);
        SyncStrokesToProject();
        RedrawRequested?.Invoke(this, EventArgs.Empty);
        StatusText = $"Undo — {_undoStack.Count} action(s) remain.";
    }

    [RelayCommand]
    void Redo()
    {
        if (_redoStack.Count == 0) return;
        var stroke = _redoStack.Pop();
        Strokes.Add(stroke);
        _undoStack.Push(stroke);
        SyncStrokesToProject();
        RedrawRequested?.Invoke(this, EventArgs.Empty);
        StatusText = "Redo applied.";
    }

    [RelayCommand]
    void SetIn()
    {
        InPointMs = CurrentTimeMs;
        StatusText = $"In point set: {InPointDisplay}";
    }

    [RelayCommand]
    void SetOut()
    {
        OutPointMs = CurrentTimeMs;
        StatusText = $"Out point set: {OutPointDisplay}";
    }

    [RelayCommand]
    void AddSegment()
    {
        if (OutPointMs <= InPointMs)
        {
            StatusText = "Out point must be after In point.";
            return;
        }

        var seg = new Segment
        {
            InMs = InPointMs,
            OutMs = OutPointMs,
            Label = $"Segment {Segments.Count + 1}"
        };
        Segments.Add(seg);
        _project.Segments = Segments.ToList();
        StatusText = $"Added {seg}";
    }

    [RelayCommand]
    void DeleteSegment(Segment segment)
    {
        Segments.Remove(segment);
        _project.Segments = Segments.ToList();
        StatusText = "Segment deleted.";
    }

    [RelayCommand]
    async Task StartRecording()
    {
        if (_audioRecorder.IsRecording)
        {
            StatusText = "Already recording.";
            return;
        }

        var status = await Permissions.RequestAsync<Permissions.Microphone>();
        if (status != PermissionStatus.Granted)
        {
            StatusText = "Microphone permission denied.";
            return;
        }

        var fileName = $"vo_{DateTime.Now:yyyyMMdd_HHmmss}.m4a";
        _pendingVoiceoverPath = Path.Combine(FileSystem.AppDataDirectory, fileName);

        try
        {
            _audioRecorder.StartRecording(_pendingVoiceoverPath);
            StatusText = "● Recording voiceover…";
        }
        catch (Exception ex)
        {
            StatusText = $"Recording error: {ex.Message}";
            _pendingVoiceoverPath = null;
        }
    }

    [RelayCommand]
    void StopRecording()
    {
        if (!_audioRecorder.IsRecording) return;

        try
        {
            _audioRecorder.StopRecording();

            if (!string.IsNullOrEmpty(_pendingVoiceoverPath))
            {
                var vo = new VoiceoverEntry
                {
                    FilePath = _pendingVoiceoverPath,
                    StartMs = CurrentTimeMs,
                    Label = $"Voiceover {Voiceovers.Count + 1}"
                };
                Voiceovers.Add(vo);
                _project.Voiceovers = Voiceovers.ToList();
                StatusText = $"Saved {vo}";
                _pendingVoiceoverPath = null;
            }
        }
        catch (Exception ex)
        {
            StatusText = $"Stop recording error: {ex.Message}";
        }
    }

    [RelayCommand]
    void DeleteVoiceover(VoiceoverEntry vo)
    {
        Voiceovers.Remove(vo);
        _project.Voiceovers = Voiceovers.ToList();
        StatusText = "Voiceover deleted.";
    }

    [RelayCommand]
    async Task SaveProject()
    {
        try
        {
            SyncAllToProject();
            await _projectService.SaveAsync(_project);
            StatusText = $"Project saved: {_project.Name}";
        }
        catch (Exception ex)
        {
            StatusText = $"Save error: {ex.Message}";
        }
    }

    [RelayCommand]
    async Task LoadProject()
    {
        try
        {
            var loaded = await _projectService.LoadAsync();
            if (loaded is null)
            {
                StatusText = "No saved project found.";
                return;
            }

            _project = loaded;
            VideoPath = loaded.VideoPath;
            VideoSourceChanged?.Invoke(this, loaded.VideoPath);

            Strokes.Clear();
            foreach (var s in loaded.Strokes) Strokes.Add(s);

            Segments.Clear();
            foreach (var s in loaded.Segments) Segments.Add(s);

            Voiceovers.Clear();
            foreach (var v in loaded.Voiceovers) Voiceovers.Add(v);

            _undoStack.Clear();
            _redoStack.Clear();
            RedrawRequested?.Invoke(this, EventArgs.Empty);
            StatusText = $"Loaded project: {_project.Name}";
        }
        catch (Exception ex)
        {
            StatusText = $"Load error: {ex.Message}";
        }
    }

    [RelayCommand]
    async Task Export()
    {
        if (string.IsNullOrEmpty(_project.VideoPath))
        {
            StatusText = "Load a video before exporting.";
            return;
        }
        if (Segments.Count == 0)
        {
            StatusText = "Add at least one segment before exporting.";
            return;
        }

        IsExporting = true;
        var progress = new Progress<string>(msg =>
            MainThread.BeginInvokeOnMainThread(() => StatusText = msg));

        try
        {
            SyncAllToProject();
            await _exportService.ExportAsync(_project, progress);
        }
        catch (Exception ex)
        {
            StatusText = $"Export error: {ex.Message}";
        }
        finally
        {
            IsExporting = false;
        }
    }

    // ── Drawing API (called from MainPage code-behind) ─────────────────────────

    public void BeginStroke(float normalizedX, float normalizedY)
    {
        if (!IsDrawMode) return;
        _currentStroke = new Stroke
        {
            R = (float)StrokeR,
            G = (float)StrokeG,
            B = (float)StrokeB,
            A = (float)StrokeAlpha,
            Thickness = StrokeThickness,
            TimeMs = CurrentTimeMs
        };
        _currentStroke.Points.Add(new StrokePoint(normalizedX, normalizedY));
    }

    public void ContinueStroke(float normalizedX, float normalizedY)
    {
        if (_currentStroke is null) return;
        _currentStroke.Points.Add(new StrokePoint(normalizedX, normalizedY));
        RedrawRequested?.Invoke(this, EventArgs.Empty);
    }

    public void EndStroke()
    {
        if (_currentStroke is null) return;

        if (_currentStroke.Points.Count >= 2)
        {
            Strokes.Add(_currentStroke);
            _undoStack.Push(_currentStroke);
            _redoStack.Clear();
            SyncStrokesToProject();
        }
        _currentStroke = null;
        RedrawRequested?.Invoke(this, EventArgs.Empty);
    }

    public Stroke? GetCurrentStroke() => _currentStroke;

    /// <summary>Called from the slider's DragCompleted event.</summary>
    public void SeekToSliderValue(double value)
    {
        var ms = value * DurationMs;
        SeekRequested?.Invoke(this, ms);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private void SyncStrokesToProject() =>
        _project.Strokes = Strokes.ToList();

    private void SyncAllToProject()
    {
        _project.Strokes = Strokes.ToList();
        _project.Segments = Segments.ToList();
        _project.Voiceovers = Voiceovers.ToList();
    }

    private static string FormatMs(double ms)
    {
        var ts = TimeSpan.FromMilliseconds(ms);
        return ts.TotalHours >= 1
            ? ts.ToString(@"h\:mm\:ss")
            : ts.ToString(@"mm\:ss");
    }
}
