using OpenSourceContributorAgent.Models;

namespace OpenSourceContributorAgent.Services;

public interface IGitHubService
{
    Task<GitHubSearchResponse<GitHubRepository>> SearchRepositoriesAsync(
        ProjectSearchCriteria criteria, 
        int page = 1, 
        int perPage = 30,
        CancellationToken cancellationToken = default);
    
    Task<GitHubSearchResponse<GitHubIssue>> SearchIssuesAsync(
        string query, 
        int page = 1, 
        int perPage = 30,
        CancellationToken cancellationToken = default);
    
    Task<GitHubIssue[]> GetRepositoryIssuesAsync(
        string owner, 
        string repo, 
        string state = "open",
        string[]? labels = null,
        int page = 1, 
        int perPage = 30,
        CancellationToken cancellationToken = default);
    
    Task<GitHubRepository> GetRepositoryAsync(
        string owner, 
        string repo,
        CancellationToken cancellationToken = default);
}