namespace OpenSourceContributorAgent.Configuration;

public class GitHubOptions
{
    public string Token { get; set; } = string.Empty;
    public string ApiUrl { get; set; } = "https://api.github.com";
}

public class OpenAIOptions
{
    public string ApiKey { get; set; } = string.Empty;
    public string ModelId { get; set; } = "gpt-4o-mini";
}

public class AzureOpenAIOptions
{
    public string Endpoint { get; set; } = string.Empty;
    public string DeploymentName { get; set; } = "gpt-4o-mini";
    public string ApiKey { get; set; } = string.Empty;
}

public class AgentOptions
{
    public string Name { get; set; } = "Open Source Contributor Assistant";
    public string Instructions { get; set; } = string.Empty;
}