using SportCoachAnnotator.Models;

namespace SportCoachAnnotator.Services;

public interface IExportService
{
    Task ExportAsync(CoachProject project, IProgress<string>? progress = null);
}
