using CommunityToolkit.Maui;
using Microsoft.Extensions.Logging;
using SkiaSharp.Views.Maui.Controls.Hosting;
using SportCoachAnnotator.Services;
using SportCoachAnnotator.ViewModels;
using SportCoachAnnotator.Views;

namespace SportCoachAnnotator;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit()
            .UseMauiCommunityToolkitMediaElement()
            .UseSkiaSharp();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        // Services
        builder.Services.AddSingleton<IFFmpegService, FFmpegService>();
        builder.Services.AddSingleton<IProjectService, ProjectService>();
        builder.Services.AddSingleton<IExportService, ExportService>();
        builder.Services.AddSingleton<IAudioRecorder, AudioRecorder>();

        // ViewModels
        builder.Services.AddTransient<MainViewModel>();

        // Views
        builder.Services.AddTransient<MainPage>();

        return builder.Build();
    }
}
