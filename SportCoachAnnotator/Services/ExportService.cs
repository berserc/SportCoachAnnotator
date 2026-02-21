using Microsoft.Maui.ApplicationModel.DataTransfer;
using SkiaSharp;
using SportCoachAnnotator.Models;

namespace SportCoachAnnotator.Services;

/// <summary>
/// Full export pipeline:
///   1. Cut each segment with FFmpeg (H.264/AAC)
///   2. Concatenate cut segments
///   3. Render SkiaSharp overlay frames as PNG sequence
///   4. Compose video with overlay (FFmpeg overlay filter)
///   5. Mix original audio with voiceovers (adelay + amix)
///   6. Share the finished MP4
/// </summary>
public class ExportService : IExportService
{
    private readonly IFFmpegService _ffmpeg;

    public ExportService(IFFmpegService ffmpeg) => _ffmpeg = ffmpeg;

    // ── Public entry point ────────────────────────────────────────────────────

    public async Task ExportAsync(CoachProject project, IProgress<string>? progress = null)
    {
        var workDir = Path.Combine(FileSystem.AppDataDirectory,
            "export_" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(workDir);

        try
        {
            // 0. Probe source video
            Report(progress, "Probing source video…");
            var info = await _ffmpeg.GetVideoInfoAsync(project.VideoPath)
                       ?? new VideoInfo { Width = 1920, Height = 1080, DurationMs = 0 };

            // 1. Cut segments
            Report(progress, "Cutting segments…");
            var segFiles = await CutSegmentsAsync(project, workDir);

            // 2. Concatenate
            Report(progress, "Concatenating segments…");
            var cutVideo = Path.Combine(workDir, "output_cut.mp4");
            await ConcatenateAsync(segFiles, workDir, cutVideo);

            // Build time-mapping (source time ↔ export time)
            var mappings = BuildMappings(project.Segments);
            double totalExportMs = mappings.Count > 0 ? mappings[^1].ExportEndMs : info.DurationMs;

            // 3. Render overlay frames
            Report(progress, "Rendering overlay frames…");
            var framesDir = Path.Combine(workDir, "frames");
            Directory.CreateDirectory(framesDir);
            int fps = project.Settings.FPS;
            RenderOverlayFrames(project, mappings, info, fps, totalExportMs, framesDir);

            // 4. Compose video + overlay
            Report(progress, "Composing overlay…");
            var overlayVideo = Path.Combine(workDir, "output_overlay.mp4");
            var framePattern = Path.Combine(framesDir, "frame_%05d.png");
            await _ffmpeg.RunFFmpegAsync(
                $"-y -i \"{cutVideo}\" " +
                $"-framerate {fps} -i \"{framePattern}\" " +
                $"-filter_complex \"[0:v][1:v]overlay=0:0\" " +
                $"-c:v libx264 -c:a aac \"{overlayVideo}\"");

            // 5. Mix voiceovers
            Report(progress, "Mixing audio…");
            var finalVideo = Path.Combine(workDir, "output_final.mp4");
            if (project.Voiceovers.Count > 0)
                await MixVoiceoversAsync(project.Voiceovers, mappings, overlayVideo, finalVideo);
            else
                File.Copy(overlayVideo, finalVideo, overwrite: true);

            // 6. Share
            Report(progress, "Sharing…");
            var outputName = $"{SanitizeFileName(project.Name)}_export_{DateTime.Now:yyyyMMdd_HHmmss}.mp4";
            var outputPath = Path.Combine(FileSystem.AppDataDirectory, outputName);
            File.Copy(finalVideo, outputPath, overwrite: true);

            await Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = "Share Annotated Video",
                File = new ShareFile(outputPath)
            });

            Report(progress, "Export complete!");
        }
        finally
        {
            try { Directory.Delete(workDir, recursive: true); } catch { /* best-effort cleanup */ }
        }
    }

    // ── Step 1: Cut ───────────────────────────────────────────────────────────

    private async Task<List<string>> CutSegmentsAsync(CoachProject project, string workDir)
    {
        var files = new List<string>();
        for (int i = 0; i < project.Segments.Count; i++)
        {
            var seg = project.Segments[i];
            var outFile = Path.Combine(workDir, $"seg_{i:D3}.mp4");
            double inSec = seg.InMs / 1000.0;
            double outSec = seg.OutMs / 1000.0;

            await _ffmpeg.RunFFmpegAsync(
                $"-y -i \"{project.VideoPath}\" " +
                $"-ss {inSec:F3} -to {outSec:F3} " +
                $"-c:v libx264 -c:a aac -preset fast \"{outFile}\"");

            files.Add(outFile);
        }
        return files;
    }

    // ── Step 2: Concatenate ───────────────────────────────────────────────────

    private async Task ConcatenateAsync(List<string> segFiles, string workDir, string outputPath)
    {
        var concatFile = Path.Combine(workDir, "concat.txt");
        var lines = segFiles.Select(f => $"file '{f.Replace("'", "'\\''")}'");
        await File.WriteAllTextAsync(concatFile, string.Join('\n', lines));

        await _ffmpeg.RunFFmpegAsync(
            $"-y -f concat -safe 0 -i \"{concatFile}\" -c copy \"{outputPath}\"");
    }

    // ── Step 3: Render PNG overlay sequence ───────────────────────────────────

    private static void RenderOverlayFrames(
        CoachProject project,
        List<SegmentMapping> mappings,
        VideoInfo info,
        int fps,
        double totalExportMs,
        string framesDir)
    {
        int width = info.Width > 0 ? info.Width : 1920;
        int height = info.Height > 0 ? info.Height : 1080;

        // Map each stroke's source timestamp to export time
        var strokeExportTimes = project.Strokes
            .Select(s => (stroke: s, exportMs: MapSourceToExport(s.TimeMs, mappings)))
            .Where(x => x.exportMs.HasValue)
            .Select(x => (x.stroke, exportMs: x.exportMs!.Value))
            .ToList();

        int totalFrames = (int)(totalExportMs / 1000.0 * fps) + 1;

        for (int frame = 0; frame < totalFrames; frame++)
        {
            double frameExportMs = frame * 1000.0 / fps;
            var framePath = Path.Combine(framesDir, $"frame_{frame + 1:D5}.png");

            using var bitmap = new SKBitmap(width, height);
            using var canvas = new SKCanvas(bitmap);
            canvas.Clear(SKColors.Transparent);

            // Draw all strokes whose export timestamp is at or before the current frame
            foreach (var (stroke, strokeExportMs) in strokeExportTimes)
            {
                if (strokeExportMs <= frameExportMs)
                    DrawStroke(canvas, stroke, width, height);
            }

            using var image = SKImage.FromBitmap(bitmap);
            using var encoded = image.Encode(SKEncodedImageFormat.Png, 100);
            using var file = File.OpenWrite(framePath);
            encoded.SaveTo(file);
        }
    }

    private static void DrawStroke(SKCanvas canvas, Stroke stroke, int width, int height)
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

    // ── Step 5: Mix voiceovers ────────────────────────────────────────────────

    private async Task MixVoiceoversAsync(
        List<VoiceoverEntry> voiceovers,
        List<SegmentMapping> mappings,
        string inputVideo,
        string outputPath)
    {
        var inputs = string.Join(" ", voiceovers.Select(v => $"-i \"{v.FilePath}\""));
        var filter = BuildAudioMixFilter(voiceovers, mappings, voiceovers.Count);

        await _ffmpeg.RunFFmpegAsync(
            $"-y -i \"{inputVideo}\" {inputs} " +
            $"-filter_complex \"{filter}\" " +
            $"-map 0:v -map \"[amixed]\" " +
            $"-c:v copy -c:a aac \"{outputPath}\"");
    }

    private static string BuildAudioMixFilter(
        List<VoiceoverEntry> voiceovers,
        List<SegmentMapping> mappings,
        int voiceoverCount)
    {
        var parts = new List<string>();
        var mixInputs = new List<string> { "[0:a]" };

        for (int i = 0; i < voiceovers.Count; i++)
        {
            double exportMs = MapSourceToExport(voiceovers[i].StartMs, mappings) ?? 0;
            int delayMs = Math.Max(0, (int)exportMs);
            parts.Add($"[{i + 1}:a]adelay={delayMs}|{delayMs}[vo{i}]");
            mixInputs.Add($"[vo{i}]");
        }

        var allInputs = string.Concat(mixInputs);
        parts.Add($"{allInputs}amix=inputs={mixInputs.Count}:duration=first:dropout_transition=3[amixed]");
        return string.Join(';', parts);
    }

    // ── Time mapping helpers ──────────────────────────────────────────────────

    private static List<SegmentMapping> BuildMappings(List<Segment> segments)
    {
        var result = new List<SegmentMapping>();
        double offset = 0;
        foreach (var seg in segments)
        {
            double duration = seg.OutMs - seg.InMs;
            result.Add(new SegmentMapping(seg.InMs, seg.OutMs, offset, offset + duration));
            offset += duration;
        }
        return result;
    }

    private static double? MapSourceToExport(double sourceTMs, List<SegmentMapping> mappings)
    {
        foreach (var m in mappings)
        {
            if (sourceTMs >= m.SourceStart && sourceTMs <= m.SourceEnd)
                return m.ExportStart + (sourceTMs - m.SourceStart);
        }
        return null;
    }

    // ── Utility ───────────────────────────────────────────────────────────────

    private static void Report(IProgress<string>? progress, string message) =>
        progress?.Report(message);

    private static string SanitizeFileName(string name) =>
        string.Concat(name.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));

    private record SegmentMapping(
        double SourceStart, double SourceEnd,
        double ExportStart, double ExportEnd);
}
