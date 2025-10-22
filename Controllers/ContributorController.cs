using Microsoft.AspNetCore.Mvc;
using OpenSourceContributorAgent.Services;

namespace OpenSourceContributorAgent.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ContributorController : ControllerBase
{
    private readonly IOpenSourceContributorAgent _agent;
    private readonly ILogger<ContributorController> _logger;

    public ContributorController(IOpenSourceContributorAgent agent, ILogger<ContributorController> logger)
    {
        _agent = agent;
        _logger = logger;
    }

    /// <summary>
    /// Find open source projects based on user criteria
    /// </summary>
    /// <param name="query">Natural language query describing what kind of projects to find</param>
    /// <returns>List of recommended projects with analysis</returns>
    [HttpPost("find-projects")]
    public async Task<IActionResult> FindProjects([FromBody] ProjectSearchRequest request)
    {
        try
        {
            _logger.LogInformation("Received project search request: {Query}", request.Query);
            
            var response = await _agent.FindProjectsAsync(request.Query, HttpContext.RequestAborted);
            
            return Ok(new { success = true, response });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing find projects request: {Query}", request.Query);
            return StatusCode(500, new { success = false, error = "An error occurred while searching for projects" });
        }
    }

    /// <summary>
    /// Analyze issues in a specific GitHub repository
    /// </summary>
    /// <param name="repository">Repository name in format 'owner/repo'</param>
    /// <returns>Analysis of beginner-friendly issues</returns>
    [HttpGet("analyze-issues/{owner}/{repo}")]
    public async Task<IActionResult> AnalyzeIssues(string owner, string repo)
    {
        try
        {
            var repositoryName = $"{owner}/{repo}";
            _logger.LogInformation("Received issue analysis request for: {Repository}", repositoryName);
            
            var response = await _agent.AnalyzeIssuesAsync(repositoryName, HttpContext.RequestAborted);
            
            return Ok(new { success = true, response });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing issues for repository: {Owner}/{Repo}", owner, repo);
            return StatusCode(500, new { success = false, error = "An error occurred while analyzing issues" });
        }
    }

    /// <summary>
    /// Get detailed contribution guidance for a specific issue
    /// </summary>
    /// <param name="owner">Repository owner</param>
    /// <param name="repo">Repository name</param>
    /// <param name="issueNumber">Issue number</param>
    /// <returns>Detailed step-by-step contribution guidance</returns>
    [HttpGet("guidance/{owner}/{repo}/{issueNumber:int}")]
    public async Task<IActionResult> GetContributionGuidance(string owner, string repo, int issueNumber)
    {
        try
        {
            var repositoryName = $"{owner}/{repo}";
            _logger.LogInformation("Received guidance request for: {Repository} issue #{IssueNumber}", repositoryName, issueNumber);
            
            var response = await _agent.GetContributionGuidanceAsync(repositoryName, issueNumber, HttpContext.RequestAborted);
            
            return Ok(new { success = true, response });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error providing guidance for {Owner}/{Repo} issue #{IssueNumber}", owner, repo, issueNumber);
            return StatusCode(500, new { success = false, error = "An error occurred while generating guidance" });
        }
    }

    /// <summary>
    /// Chat with the agent using natural language
    /// </summary>
    /// <param name="request">Chat message</param>
    /// <returns>Agent response</returns>
    [HttpPost("chat")]
    public async Task<IActionResult> Chat([FromBody] ChatRequest request)
    {
        try
        {
            _logger.LogInformation("Received chat request: {Message}", request.Message);
            
            // Determine the best action based on the message content
            string response;
            
            if (request.Message.Contains("analyze issues", StringComparison.OrdinalIgnoreCase) ||
                request.Message.Contains("issues in", StringComparison.OrdinalIgnoreCase))
            {
                // Try to extract repository name
                var repoMatch = System.Text.RegularExpressions.Regex.Match(request.Message, @"([a-zA-Z0-9_.-]+/[a-zA-Z0-9_.-]+)");
                if (repoMatch.Success)
                {
                    response = await _agent.AnalyzeIssuesAsync(repoMatch.Value, HttpContext.RequestAborted);
                }
                else
                {
                    response = "Please specify a repository name in the format 'owner/repo' (e.g., 'microsoft/vscode').";
                }
            }
            else if (request.Message.Contains("issue #", StringComparison.OrdinalIgnoreCase) ||
                     request.Message.Contains("contribute to", StringComparison.OrdinalIgnoreCase))
            {
                // Try to extract repository and issue number
                var repoMatch = System.Text.RegularExpressions.Regex.Match(request.Message, @"([a-zA-Z0-9_.-]+/[a-zA-Z0-9_.-]+)");
                var issueMatch = System.Text.RegularExpressions.Regex.Match(request.Message, @"#(\d+)");
                
                if (repoMatch.Success && issueMatch.Success)
                {
                    var issueNumber = int.Parse(issueMatch.Groups[1].Value);
                    response = await _agent.GetContributionGuidanceAsync(repoMatch.Value, issueNumber, HttpContext.RequestAborted);
                }
                else
                {
                    response = "Please specify both a repository name and issue number (e.g., 'help with issue #123 in microsoft/vscode').";
                }
            }
            else
            {
                // General project search
                response = await _agent.FindProjectsAsync(request.Message, HttpContext.RequestAborted);
            }
            
            return Ok(new { success = true, response });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing chat request: {Message}", request.Message);
            return StatusCode(500, new { success = false, error = "An error occurred while processing your request" });
        }
    }
}

public record ProjectSearchRequest(string Query);
public record ChatRequest(string Message);