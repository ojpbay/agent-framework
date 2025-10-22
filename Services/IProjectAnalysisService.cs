using OpenSourceContributorAgent.Models;

namespace OpenSourceContributorAgent.Services;

public interface IProjectAnalysisService
{
    Task<List<ProjectRecommendation>> AnalyzeAndRankProjectsAsync(
        GitHubRepository[] repositories, 
        ProjectSearchCriteria criteria,
        CancellationToken cancellationToken = default);
    
    Task<List<ContributionSuggestion>> AnalyzeIssuesForBeginnersAsync(
        GitHubIssue[] issues, 
        GitHubRepository repository,
        CancellationToken cancellationToken = default);
    
    Task<string> GenerateContributionGuidanceAsync(
        ContributionSuggestion suggestion,
        CancellationToken cancellationToken = default);
}