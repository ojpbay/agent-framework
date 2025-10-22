using System.Net.Http.Headers;
using System.Text.Json;
using System.Web;
using Microsoft.Extensions.Options;
using OpenSourceContributorAgent.Models;
using OpenSourceContributorAgent.Configuration;

namespace OpenSourceContributorAgent.Services;

public class GitHubService : IGitHubService
{
    private readonly HttpClient _httpClient;
    private readonly GitHubOptions _options;
    private readonly ILogger<GitHubService> _logger;

    public GitHubService(HttpClient httpClient, IOptions<GitHubOptions> options, ILogger<GitHubService> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;

        // Configure HTTP client
        _httpClient.BaseAddress = new Uri(_options.ApiUrl);
        _httpClient.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("OpenSourceContributorAgent", "1.0"));
        
        if (!string.IsNullOrEmpty(_options.Token))
        {
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _options.Token);
        }
    }

    public async Task<GitHubSearchResponse<GitHubRepository>> SearchRepositoriesAsync(
        ProjectSearchCriteria criteria, 
        int page = 1, 
        int perPage = 30, 
        CancellationToken cancellationToken = default)
    {
        var query = BuildRepositorySearchQuery(criteria);
        var url = $"/search/repositories?q={HttpUtility.UrlEncode(query)}&page={page}&per_page={perPage}&sort=stars&order=desc";

        _logger.LogInformation("Searching repositories with query: {Query}", query);

        try
        {
            var response = await _httpClient.GetAsync(url, cancellationToken);
            response.EnsureSuccessStatusCode();

            var content = await response.Content.ReadAsStringAsync(cancellationToken);
            var result = JsonSerializer.Deserialize<GitHubSearchResponse<GitHubRepository>>(content);
            
            return result ?? new GitHubSearchResponse<GitHubRepository>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching repositories with query: {Query}", query);
            return new GitHubSearchResponse<GitHubRepository>();
        }
    }

    public async Task<GitHubSearchResponse<GitHubIssue>> SearchIssuesAsync(
        string query, 
        int page = 1, 
        int perPage = 30, 
        CancellationToken cancellationToken = default)
    {
        var url = $"/search/issues?q={HttpUtility.UrlEncode(query)}&page={page}&per_page={perPage}&sort=created&order=desc";

        _logger.LogInformation("Searching issues with query: {Query}", query);

        try
        {
            var response = await _httpClient.GetAsync(url, cancellationToken);
            response.EnsureSuccessStatusCode();

            var content = await response.Content.ReadAsStringAsync(cancellationToken);
            var result = JsonSerializer.Deserialize<GitHubSearchResponse<GitHubIssue>>(content);
            
            return result ?? new GitHubSearchResponse<GitHubIssue>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching issues with query: {Query}", query);
            return new GitHubSearchResponse<GitHubIssue>();
        }
    }

    public async Task<GitHubIssue[]> GetRepositoryIssuesAsync(
        string owner, 
        string repo, 
        string state = "open", 
        string[]? labels = null, 
        int page = 1, 
        int perPage = 30, 
        CancellationToken cancellationToken = default)
    {
        var url = $"/repos/{owner}/{repo}/issues?state={state}&page={page}&per_page={perPage}";
        
        if (labels != null && labels.Length > 0)
        {
            url += $"&labels={string.Join(",", labels)}";
        }

        _logger.LogInformation("Getting issues for repository: {Owner}/{Repo}", owner, repo);

        try
        {
            var response = await _httpClient.GetAsync(url, cancellationToken);
            response.EnsureSuccessStatusCode();

            var content = await response.Content.ReadAsStringAsync(cancellationToken);
            var result = JsonSerializer.Deserialize<GitHubIssue[]>(content);
            
            return result ?? Array.Empty<GitHubIssue>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting issues for repository: {Owner}/{Repo}", owner, repo);
            return Array.Empty<GitHubIssue>();
        }
    }

    public async Task<GitHubRepository> GetRepositoryAsync(
        string owner, 
        string repo, 
        CancellationToken cancellationToken = default)
    {
        var url = $"/repos/{owner}/{repo}";

        _logger.LogInformation("Getting repository: {Owner}/{Repo}", owner, repo);

        try
        {
            var response = await _httpClient.GetAsync(url, cancellationToken);
            response.EnsureSuccessStatusCode();

            var content = await response.Content.ReadAsStringAsync(cancellationToken);
            var result = JsonSerializer.Deserialize<GitHubRepository>(content);
            
            return result ?? new GitHubRepository();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting repository: {Owner}/{Repo}", owner, repo);
            return new GitHubRepository();
        }
    }

    private static string BuildRepositorySearchQuery(ProjectSearchCriteria criteria)
    {
        var queryParts = new List<string>();

        // Add language filter
        if (!string.IsNullOrEmpty(criteria.Language))
        {
            queryParts.Add($"language:{criteria.Language}");
        }

        // Add keywords/framework
        if (!string.IsNullOrEmpty(criteria.Framework))
        {
            queryParts.Add($"\"{criteria.Framework}\"");
        }

        if (!string.IsNullOrEmpty(criteria.Keywords))
        {
            queryParts.Add(criteria.Keywords);
        }

        // Add topics
        if (criteria.Topics != null && criteria.Topics.Length > 0)
        {
            foreach (var topic in criteria.Topics)
            {
                queryParts.Add($"topic:{topic}");
            }
        }

        // Add stars filter
        if (criteria.MinStars > 0)
        {
            if (criteria.MaxStars != int.MaxValue)
            {
                queryParts.Add($"stars:{criteria.MinStars}..{criteria.MaxStars}");
            }
            else
            {
                queryParts.Add($"stars:>={criteria.MinStars}");
            }
        }

        // Add issues filter
        if (criteria.HasIssues)
        {
            queryParts.Add("has:issues");
        }

        // Add recent activity filter
        if (criteria.IsRecentlyActive)
        {
            var cutoffDate = DateTime.UtcNow.AddMonths(-6).ToString("yyyy-MM-dd");
            queryParts.Add($"pushed:>{cutoffDate}");
        }

        // Default filters for good open source projects
        queryParts.Add("is:public");
        queryParts.Add("archived:false");

        return string.Join(" ", queryParts);
    }
}