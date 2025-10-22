namespace OpenSourceContributorAgent.Models;

public class ProjectSearchCriteria
{
    public string? Language { get; set; }
    public string? Framework { get; set; }
    public string[]? Topics { get; set; }
    public int MinStars { get; set; } = 0;
    public int MaxStars { get; set; } = int.MaxValue;
    public bool HasIssues { get; set; } = true;
    public bool IsRecentlyActive { get; set; } = true;
    public string? Keywords { get; set; }
}

public class ProjectRecommendation
{
    public GitHubRepository Repository { get; set; } = new();
    public List<GitHubIssue> BeginnerIssues { get; set; } = new();
    public double RelevanceScore { get; set; }
    public string Reasoning { get; set; } = string.Empty;
}

public class ContributionSuggestion
{
    public GitHubIssue Issue { get; set; } = new();
    public GitHubRepository Repository { get; set; } = new();
    public double DifficultyScore { get; set; } // 1-10 scale, 1 being easiest
    public string[] RequiredSkills { get; set; } = Array.Empty<string>();
    public string EntryPointAnalysis { get; set; } = string.Empty;
    public string NextSteps { get; set; } = string.Empty;
}