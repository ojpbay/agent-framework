using System.Text.Json.Serialization;

namespace OpenSourceContributorAgent.Models;

public class GitHubIssue
{
    [JsonPropertyName("id")]
    public long Id { get; set; }

    [JsonPropertyName("number")]
    public int Number { get; set; }

    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("body")]
    public string? Body { get; set; }

    [JsonPropertyName("html_url")]
    public string HtmlUrl { get; set; } = string.Empty;

    [JsonPropertyName("state")]
    public string State { get; set; } = string.Empty;

    [JsonPropertyName("labels")]
    public GitHubLabel[] Labels { get; set; } = Array.Empty<GitHubLabel>();

    [JsonPropertyName("assignee")]
    public GitHubUser? Assignee { get; set; }

    [JsonPropertyName("assignees")]
    public GitHubUser[]? Assignees { get; set; }

    [JsonPropertyName("created_at")]
    public DateTime CreatedAt { get; set; }

    [JsonPropertyName("updated_at")]
    public DateTime UpdatedAt { get; set; }

    [JsonPropertyName("comments")]
    public int CommentsCount { get; set; }

    [JsonPropertyName("repository_url")]
    public string RepositoryUrl { get; set; } = string.Empty;

    // Helper properties for analysis
    public string RepositoryName => ExtractRepositoryName(RepositoryUrl);
    public bool HasBeginnerFriendlyLabel => Labels.Any(l => 
        l.Name.Contains("good first issue", StringComparison.OrdinalIgnoreCase) ||
        l.Name.Contains("beginner", StringComparison.OrdinalIgnoreCase) ||
        l.Name.Contains("easy", StringComparison.OrdinalIgnoreCase) ||
        l.Name.Contains("starter", StringComparison.OrdinalIgnoreCase) ||
        l.Name.Contains("help wanted", StringComparison.OrdinalIgnoreCase));

    public bool IsUnassigned => Assignee == null && (Assignees == null || !Assignees.Any());

    private static string ExtractRepositoryName(string repositoryUrl)
    {
        if (string.IsNullOrEmpty(repositoryUrl)) return string.Empty;
        
        var segments = repositoryUrl.Split('/');
        if (segments.Length >= 2)
        {
            return $"{segments[^2]}/{segments[^1]}";
        }
        
        return repositoryUrl;
    }
}

public class GitHubLabel
{
    [JsonPropertyName("id")]
    public long Id { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("color")]
    public string Color { get; set; } = string.Empty;

    [JsonPropertyName("description")]
    public string? Description { get; set; }
}