using CommunityToolkit.Maui.Core.Primitives;
using CommunityToolkit.Maui.Views;
using SkiaSharp;
using SkiaSharp.Views.Maui;
using SkiaSharp.Views.Maui.Controls;
using SportCoachAnnotator.Models;
using SportCoachAnnotator.ViewModels;

namespace SportCoachAnnotator.Views;

public partial class MainPage : ContentPage
{
    private readonly MainViewModel _vm;

    public MainPage(MainViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
        _vm = viewModel;

        // Wire ViewModel events to MediaElement and canvas
        _vm.RedrawRequested += (_, _) =>
        {
            DrawingCanvas.InvalidateSurface();
            UpdateColourSwatch();
        };
        _vm.PlayRequested += (_, _) => VideoPlayer.Play();
        _vm.PauseRequested += (_, _) => VideoPlayer.Pause();
        _vm.SeekRequested += (_, ms) => VideoPlayer.SeekTo(TimeSpan.FromMilliseconds(ms));
        _vm.VideoSourceChanged += OnVideoSourceChanged;

        // Keep swatch in sync with stroke colour sliders
        _vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(MainViewModel.StrokeR)
                               or nameof(MainViewModel.StrokeG)
                               or nameof(MainViewModel.StrokeB)
                               or nameof(MainViewModel.StrokeAlpha))
                UpdateColourSwatch();
        };
    }

    // ── Colour swatch ─────────────────────────────────────────────────────────

    private void UpdateColourSwatch() =>
        ColourSwatch.Color = new Color(
            (float)_vm.StrokeR,
            (float)_vm.StrokeG,
            (float)_vm.StrokeB,
            (float)_vm.StrokeAlpha);

    // ── MediaElement event handlers ───────────────────────────────────────────

    private void OnVideoSourceChanged(object? sender, string path)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            VideoPlayer.Source = MediaSource.FromFile(path);
        });
    }

    private void OnVideoPositionChanged(object? sender, MediaPositionChangedEventArgs e)
    {
        _vm.CurrentTimeMs = e.Position.TotalMilliseconds;
    }

    private void OnVideoMediaOpened(object? sender, EventArgs e)
    {
        _vm.DurationMs = VideoPlayer.Duration.TotalMilliseconds;
    }

    private void OnVideoStateChanged(object? sender, MediaStateChangedEventArgs e)
    {
        if (e.NewState == MediaElementState.Stopped ||
            e.NewState == MediaElementState.Paused)
        {
            _vm.IsPlaying = false;
            PlayPauseButton.Text = "▶";
        }
        else if (e.NewState == MediaElementState.Playing)
        {
            _vm.IsPlaying = true;
            PlayPauseButton.Text = "⏸";
        }
    }

    // ── Timeline slider ───────────────────────────────────────────────────────

    private void OnTimelineSliderDragCompleted(object? sender, EventArgs e)
    {
        if (sender is Slider slider)
            _vm.SeekToSliderValue(slider.Value);
    }

    // ── SkiaSharp drawing ─────────────────────────────────────────────────────

    private void OnDrawingCanvasPaintSurface(object? sender, SKPaintSurfaceEventArgs e)
    {
        var canvas = e.Surface.Canvas;
        canvas.Clear(SKColors.Transparent);

        float w = e.Info.Width;
        float h = e.Info.Height;

        foreach (var stroke in _vm.Strokes)
            RenderStroke(canvas, stroke, w, h);

        var current = _vm.GetCurrentStroke();
        if (current is not null)
            RenderStroke(canvas, current, w, h);
    }

    private static void RenderStroke(SKCanvas canvas, Stroke stroke, float width, float height)
    {
        if (stroke.Points.Count < 2) return;

        using var paint = new SKPaint
        {
            Style = SKPaintStyle.Stroke,
            Color = new SKColor(
                (byte)(stroke.R * 255),
                (byte)(stroke.G * 255),
                (byte)(stroke.B * 255),
                (byte)(stroke.A * 255)),
            StrokeWidth = stroke.Thickness,
            IsAntialias = true,
            StrokeCap = SKStrokeCap.Round,
            StrokeJoin = SKStrokeJoin.Round
        };

        using var path = new SKPath();
        path.MoveTo(stroke.Points[0].X * width, stroke.Points[0].Y * height);
        for (int i = 1; i < stroke.Points.Count; i++)
            path.LineTo(stroke.Points[i].X * width, stroke.Points[i].Y * height);

        canvas.DrawPath(path, paint);
    }

    // ── SkiaSharp touch handling ──────────────────────────────────────────────

    private void OnDrawingCanvasTouch(object? sender, SKTouchEventArgs e)
    {
        if (sender is not SKCanvasView canvas) return;

        float normX = e.Location.X / canvas.CanvasSize.Width;
        float normY = e.Location.Y / canvas.CanvasSize.Height;

        switch (e.ActionType)
        {
            case SKTouchAction.Pressed:
                _vm.BeginStroke(normX, normY);
                break;
            case SKTouchAction.Moved:
                _vm.ContinueStroke(normX, normY);
                break;
            case SKTouchAction.Released:
            case SKTouchAction.Cancelled:
                _vm.EndStroke();
                break;
        }

        e.Handled = true;
    }
}
