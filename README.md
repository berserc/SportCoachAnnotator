# SportCoachAnnotator

A .NET MAUI (C#) application for sport coaches to annotate videos — draw overlays, define trim segments, record voiceovers, and export a new annotated video.

---

## Features

- **Video Playback** — MediaElement with Play/Pause, scrubber and time display
- **Drawing Overlay** — SkiaSharp canvas over the video; toggle Draw Mode; configurable RGBA colour and stroke size; Undo/Redo
- **Segment Trimming** — Set In/Out points, add named segments, delete segments; validation (out > in)
- **Voiceover Recording** — Record audio tied to source-video time position; playback start mapped to export timeline
- **Project Save/Load** — JSON persistence in `AppDataDirectory`; stores video path, segments, strokes and voiceovers
- **Video Export** — Full FFmpeg pipeline: cut segments → concat → render SkiaSharp PNG overlay sequence → compose → mix audio → share via system Share Sheet

---

## Setup

### Prerequisites

| Requirement | Version |
|---|---|
| .NET SDK | 10.0 (Preview) |
| .NET MAUI Workload | included with .NET 10 Preview |
| Visual Studio | 2022 v17.12+ **or** VS Code + .NET MAUI extension |
| Xcode (iOS builds) | 16+ |
| Android SDK | API 21+ |

### Install .NET 10 Preview SDK

```bash
# Download from https://dotnet.microsoft.com/en-us/download/dotnet/10.0
# After install, verify:
dotnet --version   # 10.0.x
```

### Install MAUI workload

```bash
dotnet workload install maui
```

### Clone and restore

```bash
git clone https://github.com/berserc/SportCoachAnnotator.git
cd SportCoachAnnotator
dotnet restore SportCoachAnnotator.sln
```

### Build

```bash
# Android
dotnet build SportCoachAnnotator/SportCoachAnnotator.csproj -f net10.0-android

# iOS (requires macOS + Xcode)
dotnet build SportCoachAnnotator/SportCoachAnnotator.csproj -f net10.0-ios

# Windows
dotnet build SportCoachAnnotator/SportCoachAnnotator.csproj -f net10.0-windows10.0.19041.0
```

---

## NuGet Packages

| Package | Purpose |
|---|---|
| `CommunityToolkit.Maui` (9.x) | InvertedBoolConverter and general MAUI helpers |
| `CommunityToolkit.Maui.MediaElement` (4.x) | Cross-platform video player |
| `CommunityToolkit.Mvvm` (8.x) | MVVM source generators (`[ObservableProperty]`, `[RelayCommand]`) |
| `SkiaSharp.Views.Maui.Controls` (2.88.x) | Drawing canvas overlay |
| `Newtonsoft.Json` (13.x) | Project JSON serialization |

---

## FFmpeg / FFmpegKit

### Desktop (Windows / macOS)

The export service calls `ffmpeg` and `ffprobe` as external processes.  
**You must have FFmpeg installed and on your `PATH`:**

```bash
# Windows (winget)
winget install Gyan.FFmpeg

# macOS (Homebrew)
brew install ffmpeg
```

### Mobile (Android / iOS)

The `FFmpegService` has `#if ANDROID || IOS` stubs with clear `TODO` comments pointing to the FFmpegKit integration pattern.

To activate full mobile export, add the FFmpegKit NuGet package when a stable .NET MAUI binding is available:

```xml
<!-- In SportCoachAnnotator.csproj -->
<PackageReference Include="FFmpegKit.Net.Android" Version="..." Condition="$(...) == 'android'" />
<PackageReference Include="FFmpegKit.Net.iOS"     Version="..." Condition="$(...) == 'ios'" />
```

Then replace the stubs in `Services/FFmpegService.cs`:

```csharp
#if ANDROID || IOS
var session = await FFmpegKit.ExecuteAsync(arguments);
return ReturnCode.IsValueSuccess(session.GetReturnCode());
#endif
```

---

## Audio Recording

| Platform | Status |
|---|---|
| Android | Stub with full `MediaRecorder` implementation template in comments |
| iOS | Stub with full `AVAudioRecorder` implementation template in comments |
| Windows | Stub with `WinRT MediaCapture` / NAudio guidance in comments |

The `IAudioRecorder` interface is fully wired into DI and the ViewModel — replace any platform stub with the real implementation to enable recording.

---

## Project File Storage

Video files are **referenced by their original path** (not copied) for MVP simplicity.  
This means:

- Export works as long as the source file has not been moved/deleted.
- For a more robust solution, copy the video into `AppDataDirectory` on load and update `CoachProject.VideoPath` to the copy.

Project JSON files are saved to:
```
AppDataDirectory/projects/{projectId}.json
```

---

## Export Pipeline

1. **Cut** — each segment is re-encoded to H.264/AAC (`-c:v libx264 -c:a aac -preset fast`)
2. **Concat** — segments joined with `ffmpeg -f concat`
3. **Overlay** — SkiaSharp renders a PNG frame sequence; strokes are drawn if their source-time maps into the exported segments and their mapped export-time ≤ current frame time
4. **Compose** — `ffmpeg overlay=0:0` filter
5. **Audio mix** — original audio + voiceovers with `adelay` (based on export-timeline offset) + `amix`
6. **Share** — output MP4 shared via `Share.Default.RequestAsync`

**Export FPS:** always 30  
**Output location:** `AppDataDirectory/{projectName}_export_{timestamp}.mp4`

---

## Known Limitations / Issues

- Mobile FFmpeg is stubbed — export throws `NotSupportedException` on Android/iOS until FFmpegKit is integrated.
- Audio recording stubs do not save real audio files — voiceover mixing will silently fail if the file does not exist.
- Large overlay frame counts (long exports at 30 fps) may use significant temporary disk space; frames are deleted after export.
- Windows audio recording is stubbed (WinRT MediaCapture async init not yet wired).
- `ffprobe` JSON parsing uses regex for MVP robustness; replace with `System.Text.Json` for production.

---

## Architecture

```
SportCoachAnnotator/
├── Models/           CoachProject, Stroke, Segment, VoiceoverEntry, ProjectSettings, VideoInfo
├── Services/         IAudioRecorder, IProjectService, IFFmpegService, IExportService + implementations
├── ViewModels/       BaseViewModel, MainViewModel
├── Views/            MainPage.xaml + code-behind
├── Platforms/
│   ├── Android/      MainActivity, MainApplication, AndroidManifest, AudioRecorder stub
│   ├── iOS/          AppDelegate, Program, Info.plist, AudioRecorder stub
│   └── Windows/      WinUI App, Package.appxmanifest, AudioRecorder stub
└── MauiProgram.cs    DI registration
```

MVVM pattern uses `CommunityToolkit.Mvvm` source generators.  
All services are registered as singletons in `MauiProgram.cs`.
