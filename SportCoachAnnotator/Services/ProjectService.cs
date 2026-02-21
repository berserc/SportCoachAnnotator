using Newtonsoft.Json;
using SportCoachAnnotator.Models;

namespace SportCoachAnnotator.Services;

public class ProjectService : IProjectService
{
    private readonly string _projectsDirectory;

    public ProjectService()
    {
        _projectsDirectory = Path.Combine(FileSystem.AppDataDirectory, "projects");
        Directory.CreateDirectory(_projectsDirectory);
    }

    public async Task SaveAsync(CoachProject project)
    {
        project.ModifiedAt = DateTime.UtcNow;
        var filePath = GetFilePath(project.Id);
        var json = JsonConvert.SerializeObject(project, Formatting.Indented);
        await File.WriteAllTextAsync(filePath, json);
    }

    public async Task<CoachProject?> LoadAsync(string? projectId = null)
    {
        if (projectId != null)
        {
            var filePath = GetFilePath(projectId);
            if (!File.Exists(filePath)) return null;
            var json = await File.ReadAllTextAsync(filePath);
            return JsonConvert.DeserializeObject<CoachProject>(json);
        }

        // Load the most recently modified project if no id specified
        var files = Directory.GetFiles(_projectsDirectory, "*.json")
                             .OrderByDescending(File.GetLastWriteTimeUtc)
                             .ToList();
        if (files.Count == 0) return null;
        var latestJson = await File.ReadAllTextAsync(files[0]);
        return JsonConvert.DeserializeObject<CoachProject>(latestJson);
    }

    public async Task<IReadOnlyList<CoachProject>> ListProjectsAsync()
    {
        var projects = new List<CoachProject>();
        foreach (var file in Directory.GetFiles(_projectsDirectory, "*.json"))
        {
            try
            {
                var json = await File.ReadAllTextAsync(file);
                var project = JsonConvert.DeserializeObject<CoachProject>(json);
                if (project != null) projects.Add(project);
            }
            catch { /* skip corrupt files */ }
        }
        return projects.OrderByDescending(p => p.ModifiedAt).ToList();
    }

    public Task DeleteAsync(string projectId)
    {
        var filePath = GetFilePath(projectId);
        if (File.Exists(filePath)) File.Delete(filePath);
        return Task.CompletedTask;
    }

    private string GetFilePath(string projectId) =>
        Path.Combine(_projectsDirectory, $"{projectId}.json");
}
