using SportCoachAnnotator.Models;

namespace SportCoachAnnotator.Services;

public interface IProjectService
{
    Task SaveAsync(CoachProject project);
    Task<CoachProject?> LoadAsync(string? projectId = null);
    Task<IReadOnlyList<CoachProject>> ListProjectsAsync();
    Task DeleteAsync(string projectId);
}
