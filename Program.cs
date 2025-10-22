using Microsoft.Extensions.AI;
using Azure.AI.OpenAI;
using Azure.Identity;
using OpenAI;
using OpenSourceContributorAgent.Configuration;
using OpenSourceContributorAgent.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Configure options
builder.Services.Configure<GitHubOptions>(
    builder.Configuration.GetSection("GitHub"));
builder.Services.Configure<OpenAIOptions>(
    builder.Configuration.GetSection("OpenAI"));
builder.Services.Configure<AzureOpenAIOptions>(
    builder.Configuration.GetSection("AzureOpenAI"));
builder.Services.Configure<AgentOptions>(
    builder.Configuration.GetSection("Agent"));

// Add HTTP client for GitHub API
builder.Services.AddHttpClient<IGitHubService, GitHubService>();

// Configure AI services (try Azure OpenAI first, fallback to OpenAI)
var azureConfig = builder.Configuration.GetSection("AzureOpenAI");
var openAiConfig = builder.Configuration.GetSection("OpenAI");

if (!string.IsNullOrEmpty(azureConfig["Endpoint"]) && !string.IsNullOrEmpty(azureConfig["DeploymentName"]))
{
    // Use Azure OpenAI
    builder.Services.AddSingleton<IChatClient>(serviceProvider =>
    {
        var config = serviceProvider.GetRequiredService<Microsoft.Extensions.Options.IOptions<AzureOpenAIOptions>>().Value;
        
        AzureOpenAIClient azureClient;
        if (!string.IsNullOrEmpty(config.ApiKey))
        {
            azureClient = new AzureOpenAIClient(new Uri(config.Endpoint), new Azure.AzureKeyCredential(config.ApiKey));
        }
        else
        {
            azureClient = new AzureOpenAIClient(new Uri(config.Endpoint), new AzureCliCredential());
        }
        
        return azureClient.GetChatClient(config.DeploymentName).AsIChatClient();
    });
}
else if (!string.IsNullOrEmpty(openAiConfig["ApiKey"]))
{
    // Use OpenAI
    builder.Services.AddSingleton<IChatClient>(serviceProvider =>
    {
        var config = serviceProvider.GetRequiredService<Microsoft.Extensions.Options.IOptions<OpenAIOptions>>().Value;
        var client = new OpenAIClient(config.ApiKey);
        return client.GetChatClient(config.ModelId).AsIChatClient();
    });
}
else
{
    throw new InvalidOperationException("Please configure either OpenAI or Azure OpenAI settings in appsettings.json");
}

// Register application services
builder.Services.AddScoped<IGitHubService, GitHubService>();
builder.Services.AddScoped<IProjectAnalysisService, ProjectAnalysisService>();
builder.Services.AddScoped<IOpenSourceContributorAgent, OpenSourceContributorAgent.Services.OpenSourceContributorAgent>();

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

// Simple health check endpoint
app.MapGet("/", () => "Open Source Contributor Agent is running! Try /swagger for API documentation.");

// Console interface for testing
if (args.Contains("--console"))
{
    await RunConsoleInterface(app.Services);
    return;
}

app.Run();

static async Task RunConsoleInterface(IServiceProvider services)
{
    using var scope = services.CreateScope();
    var agent = scope.ServiceProvider.GetRequiredService<IOpenSourceContributorAgent>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    Console.WriteLine("🤖 Open Source Contributor Agent");
    Console.WriteLine("================================");
    Console.WriteLine("I help you find great open source projects to contribute to!");
    Console.WriteLine();
    Console.WriteLine("Try asking me things like:");
    Console.WriteLine("- 'Find me JavaScript projects using React'");
    Console.WriteLine("- 'Show me Python projects for machine learning'");
    Console.WriteLine("- 'Analyze issues in microsoft/vscode'");
    Console.WriteLine("- 'Help me contribute to issue #123 in microsoft/vscode'");
    Console.WriteLine();
    Console.WriteLine("Type 'exit' to quit.");
    Console.WriteLine();

    while (true)
    {
        Console.Write("You: ");
        var input = Console.ReadLine();

        if (string.IsNullOrWhiteSpace(input) || input.ToLowerInvariant() == "exit")
        {
            Console.WriteLine("Goodbye! Happy contributing! 🚀");
            break;
        }

        try
        {
            Console.WriteLine();
            Console.WriteLine("🤖 Agent: Let me help you with that...");
            Console.WriteLine();

            // Determine which method to call based on input
            string response;
            if (input.Contains("analyze issues", StringComparison.OrdinalIgnoreCase) ||
                input.Contains("issues in", StringComparison.OrdinalIgnoreCase))
            {
                // Extract repository name for issue analysis
                var repoMatch = System.Text.RegularExpressions.Regex.Match(input, @"([a-zA-Z0-9_.-]+/[a-zA-Z0-9_.-]+)");
                if (repoMatch.Success)
                {
                    response = await agent.AnalyzeIssuesAsync(repoMatch.Value);
                }
                else
                {
                    response = "Please specify a repository name in the format 'owner/repo' (e.g., 'microsoft/vscode').";
                }
            }
            else if (input.Contains("issue #", StringComparison.OrdinalIgnoreCase) ||
                     input.Contains("contribute to", StringComparison.OrdinalIgnoreCase))
            {
                // Extract repository and issue number for guidance
                var repoMatch = System.Text.RegularExpressions.Regex.Match(input, @"([a-zA-Z0-9_.-]+/[a-zA-Z0-9_.-]+)");
                var issueMatch = System.Text.RegularExpressions.Regex.Match(input, @"#(\d+)");
                
                if (repoMatch.Success && issueMatch.Success)
                {
                    var issueNumber = int.Parse(issueMatch.Groups[1].Value);
                    response = await agent.GetContributionGuidanceAsync(repoMatch.Value, issueNumber);
                }
                else
                {
                    response = "Please specify both a repository name and issue number (e.g., 'help with issue #123 in microsoft/vscode').";
                }
            }
            else
            {
                // General project search
                response = await agent.FindProjectsAsync(input);
            }

            Console.WriteLine(response);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error processing user input: {Input}", input);
            Console.WriteLine("❌ Sorry, I encountered an error. Please try again or be more specific about what you're looking for.");
        }

        Console.WriteLine();
        Console.WriteLine(new string('-', 80));
        Console.WriteLine();
    }
}