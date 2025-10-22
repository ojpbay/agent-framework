using Microsoft.Extensions.AI;
using OpenSourceContributorAgent.Models;
using System.Text;

namespace OpenSourceContributorAgent.Services;

public class ProjectAnalysisService : IProjectAnalysisService
{
    private readonly IChatClient _chatClient;
    private readonly ILogger<ProjectAnalysisService> _logger;

    public ProjectAnalysisService(IChatClient chatClient, ILogger<ProjectAnalysisService> logger)
    {
        _chatClient = chatClient;
        _logger = logger;
    }

    public async Task<List<ProjectRecommendation>> AnalyzeAndRankProjectsAsync(
        GitHubRepository[] repositories, 
        ProjectSearchCriteria criteria, 
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Analyzing {Count} repositories for ranking", repositories.Length);

        var recommendations = new List<ProjectRecommendation>();

        foreach (var repo in repositories)
        {
            try
            {
                var relevanceScore = CalculateRelevanceScore(repo, criteria);
                var reasoning = await GenerateProjectReasoningAsync(repo, criteria, cancellationToken);

                recommendations.Add(new ProjectRecommendation
                {
                    Repository = repo,
                    RelevanceScore = relevanceScore,
                    Reasoning = reasoning
                });
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to analyze repository: {RepoName}", repo.FullName);
            }
        }

        return recommendations.OrderByDescending(r => r.RelevanceScore).ToList();
    }

    public async Task<List<ContributionSuggestion>> AnalyzeIssuesForBeginnersAsync(
        GitHubIssue[] issues, 
        GitHubRepository repository, 
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Analyzing {Count} issues for beginner-friendliness in {RepoName}", 
            issues.Length, repository.FullName);

        var suggestions = new List<ContributionSuggestion>();

        foreach (var issue in issues.Take(10)) // Limit to avoid rate limits
        {
            try
            {
                var difficultyScore = CalculateDifficultyScore(issue);
                var requiredSkills = ExtractRequiredSkills(issue, repository);
                var analysis = await GenerateIssueAnalysisAsync(issue, repository, cancellationToken);

                suggestions.Add(new ContributionSuggestion
                {
                    Issue = issue,
                    Repository = repository,
                    DifficultyScore = difficultyScore,
                    RequiredSkills = requiredSkills,
                    EntryPointAnalysis = analysis
                });
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to analyze issue: {IssueNumber}", issue.Number);
            }
        }

        return suggestions.OrderBy(s => s.DifficultyScore).ToList();
    }

    public async Task<string> GenerateContributionGuidanceAsync(
        ContributionSuggestion suggestion, 
        CancellationToken cancellationToken = default)
    {
        var prompt = $"""
        You are an experienced open source contributor and mentor. Provide detailed, actionable guidance for a new contributor who wants to work on this GitHub issue.

        Repository: {suggestion.Repository.FullName}
        Repository Description: {suggestion.Repository.Description ?? "No description available"}
        Language: {suggestion.Repository.Language ?? "Unknown"}

        Issue #{suggestion.Issue.Number}: {suggestion.Issue.Title}
        Issue Description: {suggestion.Issue.Body ?? "No description available"}
        Labels: {string.Join(", ", suggestion.Issue.Labels.Select(l => l.Name))}

        Difficulty Score: {suggestion.DifficultyScore}/10 (1 = easiest, 10 = hardest)
        Required Skills: {string.Join(", ", suggestion.RequiredSkills)}

        Please provide:
        1. A clear explanation of what the issue is asking for
        2. Step-by-step guidance on how to approach this contribution
        3. What to research or learn before starting
        4. Potential challenges and how to overcome them
        5. How to test the changes
        6. Best practices for submitting a pull request

        Keep the guidance encouraging, practical, and specific to this particular issue and repository.
        """;

        try
        {
            var messages = new List<ChatMessage> { new(ChatRole.User, prompt) };
            var response = await _chatClient.GetResponseAsync(messages, cancellationToken: cancellationToken);
            return response.Text ?? "Unable to generate guidance at this time.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate contribution guidance for issue {IssueNumber}", 
                suggestion.Issue.Number);
            return "Unable to generate guidance at this time. Please refer to the repository's contribution guidelines.";
        }
    }

    private double CalculateRelevanceScore(GitHubRepository repo, ProjectSearchCriteria criteria)
    {
        double score = 0;

        // Language match
        if (!string.IsNullOrEmpty(criteria.Language) && 
            string.Equals(repo.Language, criteria.Language, StringComparison.OrdinalIgnoreCase))
        {
            score += 30;
        }

        // Framework/Keywords in description
        if (!string.IsNullOrEmpty(criteria.Framework) && 
            repo.Description != null && 
            repo.Description.Contains(criteria.Framework, StringComparison.OrdinalIgnoreCase))
        {
            score += 25;
        }

        // Stars (popularity indicator)
        if (repo.StargazersCount > 1000) score += 20;
        else if (repo.StargazersCount > 100) score += 15;
        else if (repo.StargazersCount > 10) score += 10;

        // Recent activity
        if (repo.UpdatedAt > DateTime.UtcNow.AddMonths(-1)) score += 15;
        else if (repo.UpdatedAt > DateTime.UtcNow.AddMonths(-6)) score += 10;

        // Issues availability
        if (repo.OpenIssuesCount > 0) score += 10;

        return Math.Min(score, 100); // Cap at 100
    }

    private double CalculateDifficultyScore(GitHubIssue issue)
    {
        double score = 5.0; // Start with medium difficulty

        // Check for beginner-friendly labels
        if (issue.HasBeginnerFriendlyLabel)
        {
            score -= 3.0;
        }

        // Check if assigned
        if (!issue.IsUnassigned)
        {
            score += 2.0;
        }

        // Number of comments (more comments might indicate complexity)
        if (issue.CommentsCount > 10) score += 1.5;
        else if (issue.CommentsCount > 5) score += 0.5;

        // Age of issue (very old issues might be stale or complex)
        var ageInDays = (DateTime.UtcNow - issue.CreatedAt).Days;
        if (ageInDays > 365) score += 2.0;
        else if (ageInDays < 30) score -= 1.0;

        // Issue title/body length (longer might be more complex)
        if ((issue.Body?.Length ?? 0) > 1000) score += 1.0;
        if (issue.Title.Length > 100) score += 0.5;

        return Math.Max(1.0, Math.Min(score, 10.0)); // Clamp between 1-10
    }

    private string[] ExtractRequiredSkills(GitHubIssue issue, GitHubRepository repository)
    {
        var skills = new List<string>();

        // Add primary language
        if (!string.IsNullOrEmpty(repository.Language))
        {
            skills.Add(repository.Language);
        }

        // Extract skills from labels
        foreach (var label in issue.Labels)
        {
            var labelName = label.Name.ToLowerInvariant();
            
            if (labelName.Contains("frontend")) skills.Add("Frontend Development");
            if (labelName.Contains("backend")) skills.Add("Backend Development");
            if (labelName.Contains("api")) skills.Add("API Development");
            if (labelName.Contains("ui") || labelName.Contains("ux")) skills.Add("UI/UX");
            if (labelName.Contains("test")) skills.Add("Testing");
            if (labelName.Contains("doc")) skills.Add("Documentation");
            if (labelName.Contains("bug")) skills.Add("Debugging");
            if (labelName.Contains("feature")) skills.Add("Feature Development");
        }

        // Extract from issue content
        var content = $"{issue.Title} {issue.Body}".ToLowerInvariant();
        
        if (content.Contains("css") || content.Contains("style")) skills.Add("CSS");
        if (content.Contains("javascript") || content.Contains("js")) skills.Add("JavaScript");
        if (content.Contains("html")) skills.Add("HTML");
        if (content.Contains("react")) skills.Add("React");
        if (content.Contains("angular")) skills.Add("Angular");
        if (content.Contains("vue")) skills.Add("Vue.js");
        if (content.Contains("database") || content.Contains("sql")) skills.Add("Database");

        return skills.Distinct().ToArray();
    }

    private async Task<string> GenerateProjectReasoningAsync(
        GitHubRepository repo, 
        ProjectSearchCriteria criteria, 
        CancellationToken cancellationToken)
    {
        var prompt = $"""
        Analyze why this GitHub repository would be a good match for someone looking to contribute to open source projects.

        Repository: {repo.FullName}
        Description: {repo.Description ?? "No description available"}
        Language: {repo.Language ?? "Unknown"}
        Stars: {repo.StargazersCount}
        Open Issues: {repo.OpenIssuesCount}
        Last Updated: {repo.UpdatedAt:yyyy-MM-dd}

        User is looking for projects with:
        - Language: {criteria.Language ?? "Any"}
        - Framework/Technology: {criteria.Framework ?? "Any"}
        - Keywords: {criteria.Keywords ?? "None specified"}

        Provide a concise 2-3 sentence explanation of why this project is a good fit, focusing on learning opportunities and contribution potential.
        """;

        try
        {
            var messages = new List<ChatMessage> { new(ChatRole.User, prompt) };
            var response = await _chatClient.GetResponseAsync(messages, cancellationToken: cancellationToken);
            return response.Text ?? "Good project for open source contributions.";
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to generate reasoning for repository: {RepoName}", repo.FullName);
            return "This project matches your criteria and appears to be actively maintained.";
        }
    }

    private async Task<string> GenerateIssueAnalysisAsync(
        GitHubIssue issue, 
        GitHubRepository repository, 
        CancellationToken cancellationToken)
    {
        var prompt = $"""
        Analyze this GitHub issue for a new contributor. Determine if it's suitable for beginners and provide insights.

        Repository: {repository.FullName} ({repository.Language})
        Issue #{issue.Number}: {issue.Title}
        Labels: {string.Join(", ", issue.Labels.Select(l => l.Name))}
        Comments: {issue.CommentsCount}
        Created: {issue.CreatedAt:yyyy-MM-dd}

        Issue Description:
        {issue.Body ?? "No description provided"}

        Provide a brief analysis (2-3 sentences) covering:
        1. Whether this is beginner-friendly and why
        2. What type of work is required
        3. Any potential learning opportunities

        Be concise and practical.
        """;

        try
        {
            var messages = new List<ChatMessage> { new(ChatRole.User, prompt) };
            var response = await _chatClient.GetResponseAsync(messages, cancellationToken: cancellationToken);
            return response.Text ?? "Analysis unavailable.";
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to analyze issue {IssueNumber}", issue.Number);
            return "This issue requires further review to determine its suitability for new contributors.";
        }
    }
}