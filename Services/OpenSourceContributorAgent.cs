using System.ComponentModel;
using Microsoft.Extensions.AI;
using OpenSourceContributorAgent.Models;

namespace OpenSourceContributorAgent.Services;

public interface IOpenSourceContributorAgent
{
    Task<string> FindProjectsAsync(string userQuery, CancellationToken cancellationToken = default);
    Task<string> AnalyzeIssuesAsync(string repositoryName, CancellationToken cancellationToken = default);
    Task<string> GetContributionGuidanceAsync(string repositoryName, int issueNumber, CancellationToken cancellationToken = default);
}

public class OpenSourceContributorAgent : IOpenSourceContributorAgent
{
    private readonly IGitHubService _gitHubService;
    private readonly IProjectAnalysisService _analysisService;
    private readonly IChatClient _chatClient;
    private readonly ILogger<OpenSourceContributorAgent> _logger;

    // AI Function tools for the agent
    private readonly AIFunction[] _tools;

    public OpenSourceContributorAgent(
        IGitHubService gitHubService,
        IProjectAnalysisService analysisService,
        IChatClient chatClient,
        ILogger<OpenSourceContributorAgent> logger)
    {
        _gitHubService = gitHubService;
        _analysisService = analysisService;
        _chatClient = chatClient;
        _logger = logger;

        // Define AI function tools
        _tools = new AIFunction[]
        {
            AIFunctionFactory.Create(FindOpenSourceProjects),
            AIFunctionFactory.Create(GetRepositoryIssues),
            AIFunctionFactory.Create(GetContributionGuidance)
        };
    }

    public async Task<string> FindProjectsAsync(string userQuery, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Processing project search request: {Query}", userQuery);

        var messages = new List<ChatMessage>
        {
            new(ChatRole.System, """
                You are an expert open source contributor assistant. Your job is to help users find great open source projects to contribute to based on their interests, skills, and learning goals.

                When a user asks about finding projects, use the FindOpenSourceProjects function to search GitHub. Extract relevant criteria from their request such as:
                - Programming language preferences
                - Framework or technology interests  
                - Skill level (beginner, intermediate, advanced)
                - Project size preferences
                - Specific domains or topics they're interested in

                Provide helpful, encouraging responses that guide them toward making their first contributions.
                """),
            new(ChatRole.User, userQuery)
        };

        try
        {
            var options = new ChatOptions
            {
                Tools = _tools
            };

            var response = await _chatClient.GetResponseAsync(messages, options, cancellationToken);
            return response.Text ?? "I apologize, but I couldn't process your request at the moment.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing project search request");
            return "I encountered an error while searching for projects. Please try again or be more specific about what technologies or types of projects you're interested in.";
        }
    }

    public async Task<string> AnalyzeIssuesAsync(string repositoryName, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Processing issue analysis request for: {Repository}", repositoryName);

        var messages = new List<ChatMessage>
        {
            new(ChatRole.System, """
                You are an expert at analyzing GitHub issues to help new contributors find suitable tasks. When a user asks about issues in a specific repository, use the GetRepositoryIssues function to fetch and analyze the available issues.

                Focus on identifying issues that are:
                - Beginner-friendly (good first issue, help wanted labels)
                - Well-documented and clearly described
                - Not too complex for new contributors
                - Active and not stale

                Provide clear recommendations with explanations of why each issue might be a good starting point.
                """),
            new(ChatRole.User, $"Please analyze the issues in the repository: {repositoryName}")
        };

        try
        {
            var options = new ChatOptions
            {
                Tools = _tools
            };

            var response = await _chatClient.GetResponseAsync(messages, options, cancellationToken);
            return response.Text ?? "I apologize, but I couldn't analyze the issues at the moment.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing issues for repository: {Repository}", repositoryName);
            return "I encountered an error while analyzing the issues. Please check the repository name and try again.";
        }
    }

    public async Task<string> GetContributionGuidanceAsync(string repositoryName, int issueNumber, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Processing contribution guidance request for: {Repository} issue #{IssueNumber}", repositoryName, issueNumber);

        var messages = new List<ChatMessage>
        {
            new(ChatRole.System, """
                You are an experienced open source maintainer and mentor. When someone asks for guidance on contributing to a specific issue, use the GetContributionGuidance function to provide detailed, actionable advice.

                Your guidance should be:
                - Step-by-step and easy to follow
                - Encouraging and supportive for new contributors
                - Specific to the issue and repository
                - Include practical next steps and resources
                """),
            new(ChatRole.User, $"I want to contribute to issue #{issueNumber} in {repositoryName}. Can you provide detailed guidance?")
        };

        try
        {
            var options = new ChatOptions
            {
                Tools = _tools
            };

            var response = await _chatClient.GetResponseAsync(messages, options, cancellationToken);
            return response.Text ?? "I apologize, but I couldn't provide guidance at the moment.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error providing contribution guidance for {Repository} issue #{IssueNumber}", repositoryName, issueNumber);
            return "I encountered an error while generating guidance. Please check the repository and issue number and try again.";
        }
    }

    // AI Function: Find Open Source Projects
    [Description("Search for open source projects on GitHub based on user criteria like programming language, framework, or technology interests")]
    private async Task<string> FindOpenSourceProjects(
        [Description("Programming language (e.g., 'JavaScript', 'Python', 'C#')")] string? language = null,
        [Description("Framework or technology (e.g., 'React', 'Angular', '.NET', 'Django')")] string? framework = null,
        [Description("Additional keywords or topics")] string? keywords = null,
        [Description("Minimum number of GitHub stars")] int minStars = 10,
        [Description("Maximum number of stars to avoid overly large projects")] int maxStars = 10000)
    {
        try
        {
            var criteria = new ProjectSearchCriteria
            {
                Language = language,
                Framework = framework,
                Keywords = keywords,
                MinStars = minStars,
                MaxStars = maxStars,
                HasIssues = true,
                IsRecentlyActive = true
            };

            var searchResult = await _gitHubService.SearchRepositoriesAsync(criteria, perPage: 10);
            
            if (searchResult.Items.Length == 0)
            {
                return "I couldn't find any repositories matching your criteria. Try broadening your search or using different keywords.";
            }

            var recommendations = await _analysisService.AnalyzeAndRankProjectsAsync(searchResult.Items, criteria);
            
            var result = new System.Text.StringBuilder();
            result.AppendLine($"I found {recommendations.Count} great open source projects for you:\n");

            foreach (var rec in recommendations.Take(5))
            {
                var repo = rec.Repository;
                result.AppendLine($"## {repo.Name}");
                result.AppendLine($"**Repository:** {repo.FullName}");
                result.AppendLine($"**Description:** {repo.Description ?? "No description available"}");
                result.AppendLine($"**Language:** {repo.Language ?? "Multiple"}");
                result.AppendLine($"**Stars:** ⭐ {repo.StargazersCount:N0}");
                result.AppendLine($"**Open Issues:** 🔍 {repo.OpenIssuesCount}");
                result.AppendLine($"**Why it's great:** {rec.Reasoning}");
                result.AppendLine($"**Link:** {repo.HtmlUrl}");
                result.AppendLine();
            }

            result.AppendLine("Would you like me to analyze the issues in any of these repositories to find good contribution opportunities?");
            
            return result.ToString();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in FindOpenSourceProjects function");
            return "I encountered an error while searching for projects. Please try again with different criteria.";
        }
    }

    // AI Function: Get Repository Issues
    [Description("Analyze issues in a specific GitHub repository to find beginner-friendly contribution opportunities")]
    private async Task<string> GetRepositoryIssues(
        [Description("Repository name in format 'owner/repo' (e.g., 'microsoft/vscode')")] string repositoryName)
    {
        try
        {
            var parts = repositoryName.Split('/');
            if (parts.Length != 2)
            {
                return "Please provide the repository name in the format 'owner/repo' (e.g., 'microsoft/vscode').";
            }

            var owner = parts[0];
            var repo = parts[1];

            // Get repository info
            var repository = await _gitHubService.GetRepositoryAsync(owner, repo);
            if (string.IsNullOrEmpty(repository.Name))
            {
                return $"Repository '{repositoryName}' not found. Please check the name and try again.";
            }

            // Get beginner-friendly issues
            var beginnerIssues = await _gitHubService.GetRepositoryIssuesAsync(
                owner, repo, labels: new[] { "good first issue", "beginner", "help wanted", "easy" });
            
            // If no labeled issues, get recent open issues
            if (beginnerIssues.Length == 0)
            {
                beginnerIssues = await _gitHubService.GetRepositoryIssuesAsync(owner, repo, perPage: 20);
            }

            if (beginnerIssues.Length == 0)
            {
                return $"No open issues found in {repositoryName}. This repository might not be actively seeking contributions right now.";
            }

            var suggestions = await _analysisService.AnalyzeIssuesForBeginnersAsync(beginnerIssues, repository);
            
            var result = new System.Text.StringBuilder();
            result.AppendLine($"## Issues Analysis for {repository.FullName}\n");
            result.AppendLine($"**Repository Description:** {repository.Description ?? "No description available"}");
            result.AppendLine($"**Language:** {repository.Language ?? "Multiple languages"}");
            result.AppendLine($"**Total Open Issues:** {repository.OpenIssuesCount}\n");

            if (suggestions.Any())
            {
                result.AppendLine("### 🎯 Best Issues for New Contributors:\n");
                
                foreach (var suggestion in suggestions.Take(5))
                {
                    var issue = suggestion.Issue;
                    result.AppendLine($"#### Issue #{issue.Number}: {issue.Title}");
                    result.AppendLine($"**Difficulty:** {suggestion.DifficultyScore:F1}/10 ⭐");
                    result.AppendLine($"**Skills Needed:** {string.Join(", ", suggestion.RequiredSkills)}");
                    result.AppendLine($"**Labels:** {string.Join(", ", issue.Labels.Select(l => l.Name))}");
                    result.AppendLine($"**Analysis:** {suggestion.EntryPointAnalysis}");
                    result.AppendLine($"**Link:** {issue.HtmlUrl}");
                    result.AppendLine();
                }
            }
            else
            {
                result.AppendLine("I couldn't find any particularly beginner-friendly issues, but that doesn't mean you can't contribute! Consider:");
                result.AppendLine("- Looking at documentation improvements");
                result.AppendLine("- Reporting bugs you encounter");
                result.AppendLine("- Asking maintainers about areas needing help");
            }

            result.AppendLine("Would you like detailed guidance on how to approach any specific issue?");
            return result.ToString();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing issues for repository: {Repository}", repositoryName);
            return "I encountered an error while analyzing the issues. Please check the repository name and try again.";
        }
    }

    // AI Function: Get Contribution Guidance
    [Description("Get detailed step-by-step guidance for contributing to a specific GitHub issue")]
    private async Task<string> GetContributionGuidance(
        [Description("Repository name in format 'owner/repo'")] string repositoryName,
        [Description("Issue number")] int issueNumber)
    {
        try
        {
            var parts = repositoryName.Split('/');
            if (parts.Length != 2)
            {
                return "Please provide the repository name in the format 'owner/repo' (e.g., 'microsoft/vscode').";
            }

            var owner = parts[0];
            var repo = parts[1];

            // Get repository and issue details
            var repository = await _gitHubService.GetRepositoryAsync(owner, repo);
            if (string.IsNullOrEmpty(repository.Name))
            {
                return $"Repository '{repositoryName}' not found.";
            }

            var issues = await _gitHubService.GetRepositoryIssuesAsync(owner, repo, perPage: 100);
            var issue = issues.FirstOrDefault(i => i.Number == issueNumber);
            
            if (issue == null)
            {
                return $"Issue #{issueNumber} not found in {repositoryName}. Please check the issue number.";
            }

            // Create contribution suggestion
            var suggestion = new ContributionSuggestion
            {
                Issue = issue,
                Repository = repository,
                DifficultyScore = CalculateBasicDifficultyScore(issue),
                RequiredSkills = ExtractBasicSkills(issue, repository)
            };

            var guidance = await _analysisService.GenerateContributionGuidanceAsync(suggestion);
            
            var result = new System.Text.StringBuilder();
            result.AppendLine($"# 🚀 Contribution Guide: Issue #{issue.Number}\n");
            result.AppendLine($"**Repository:** {repository.FullName}");
            result.AppendLine($"**Issue:** {issue.Title}");
            result.AppendLine($"**Link:** {issue.HtmlUrl}");
            result.AppendLine($"**Estimated Difficulty:** {suggestion.DifficultyScore:F1}/10\n");
            
            result.AppendLine("## 📋 Detailed Guidance\n");
            result.AppendLine(guidance);
            
            result.AppendLine("\n## 🎯 Quick Tips for Success");
            result.AppendLine("- ✅ Read the repository's CONTRIBUTING.md file");
            result.AppendLine("- ✅ Fork the repository and create a feature branch");
            result.AppendLine("- ✅ Comment on the issue to let maintainers know you're working on it");
            result.AppendLine("- ✅ Start small and ask questions if you're unsure");
            result.AppendLine("- ✅ Test your changes thoroughly before submitting");
            result.AppendLine("- ✅ Write clear commit messages and PR descriptions");

            return result.ToString();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error providing guidance for {Repository} issue #{IssueNumber}", repositoryName, issueNumber);
            return "I encountered an error while generating guidance. Please check the repository and issue number and try again.";
        }
    }

    private static double CalculateBasicDifficultyScore(GitHubIssue issue)
    {
        double score = 5.0;
        
        if (issue.HasBeginnerFriendlyLabel) score -= 2.0;
        if (!issue.IsUnassigned) score += 1.0;
        if (issue.CommentsCount > 10) score += 1.0;
        
        return Math.Max(1.0, Math.Min(score, 10.0));
    }

    private static string[] ExtractBasicSkills(GitHubIssue issue, GitHubRepository repository)
    {
        var skills = new List<string>();
        
        if (!string.IsNullOrEmpty(repository.Language))
            skills.Add(repository.Language);
            
        var content = $"{issue.Title} {issue.Body}".ToLowerInvariant();
        
        if (content.Contains("frontend") || content.Contains("ui")) skills.Add("Frontend");
        if (content.Contains("backend") || content.Contains("api")) skills.Add("Backend");
        if (content.Contains("test")) skills.Add("Testing");
        if (content.Contains("doc")) skills.Add("Documentation");
        
        return skills.Distinct().ToArray();
    }
}