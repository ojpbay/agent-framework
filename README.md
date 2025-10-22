# Open Source Contributor Agent

A C# agent built using Microsoft's Agent Framework that helps developers find open source projects on GitHub and suggests good first issues for contributing to the open-source community.

## Features

🔍 **Smart Project Discovery**
- Search GitHub repositories based on programming language, frameworks, and technologies
- Analyze project quality, activity, and beginner-friendliness
- Get AI-powered recommendations with detailed explanations

🎯 **Issue Analysis**  
- Find beginner-friendly issues in repositories
- Analyze issue difficulty and required skills
- Filter for "good first issue", "help wanted", and similar labels

📚 **Contribution Guidance**
- Get step-by-step guidance for specific issues
- Understand what skills are needed
- Learn best practices for contributing

🤖 **AI-Powered Assistant**
- Natural language interface
- Uses advanced AI to understand your interests and skill level
- Provides personalized recommendations

## Setup

### Prerequisites

- .NET 8.0 SDK
- GitHub Personal Access Token (for API access)
- OpenAI API Key or Azure OpenAI access

### Installation

1. Clone this repository:
```bash
git clone <repository-url>
cd agent-framework
```

2. Install dependencies:
```bash
dotnet restore
```

3. Configure your settings in `appsettings.Development.json`:

```json
{
  "GitHub": {
    "Token": "your-github-personal-access-token",
    "ApiUrl": "https://api.github.com"
  },
  "OpenAI": {
    "ApiKey": "your-openai-api-key",
    "ModelId": "gpt-4o-mini"
  }
}
```

**Or for Azure OpenAI:**

```json
{
  "AzureOpenAI": {
    "Endpoint": "https://your-resource.openai.azure.com",
    "DeploymentName": "gpt-4o-mini",
    "ApiKey": "your-azure-openai-key"
  }
}
```

### Getting API Keys

#### GitHub Personal Access Token
1. Go to GitHub Settings → Developer settings → Personal access tokens
2. Generate a new token with `public_repo` scope
3. Copy the token to your configuration

#### OpenAI API Key
1. Visit [OpenAI Platform](https://platform.openai.com/api-keys)
2. Create a new API key
3. Copy the key to your configuration

#### Azure OpenAI (Alternative)
1. Create an Azure OpenAI resource in the Azure Portal
2. Deploy a GPT model (gpt-4o-mini recommended)
3. Get your endpoint and API key from the resource

## Usage

### Console Interface

Run the agent in console mode for interactive testing:

```bash
dotnet run --console
```

Example interactions:
- "Find me JavaScript projects using React"
- "Show me Python projects for machine learning"
- "Analyze issues in microsoft/vscode"
- "Help me contribute to issue #123 in microsoft/vscode"

### Web API

Run the web API:

```bash
dotnet run
```

The API will be available at `https://localhost:7000` (or similar). Visit `/swagger` for API documentation.

#### API Endpoints

**Find Projects:**
```http
POST /api/contributor/find-projects
Content-Type: application/json

{
    "query": "Find me C# projects using .NET that are good for beginners"
}
```

**Analyze Issues:**
```http
GET /api/contributor/analyze-issues/microsoft/vscode
```

**Get Contribution Guidance:**
```http
GET /api/contributor/guidance/microsoft/vscode/123
```

**Chat Interface:**
```http
POST /api/contributor/chat
Content-Type: application/json

{
    "message": "I want to contribute to React projects. What do you recommend?"
}
```

## How It Works

The agent uses several key components:

1. **GitHub Service** - Integrates with GitHub's REST API to search repositories and issues
2. **Project Analysis Service** - Uses AI to analyze projects and issues for beginner-friendliness
3. **Agent Framework Integration** - Leverages Microsoft's Agent Framework with AI function calling
4. **Smart Filtering** - Applies heuristics to identify good contribution opportunities

### AI Functions

The agent exposes three main AI functions:

- `FindOpenSourceProjects` - Searches GitHub based on user criteria
- `GetRepositoryIssues` - Analyzes issues in a specific repository  
- `GetContributionGuidance` - Provides detailed guidance for contributing to an issue

### Analysis Criteria

The agent considers multiple factors when recommending projects and issues:

**For Projects:**
- Programming language match
- Framework/technology relevance
- Project activity and maintenance
- Community size and engagement
- Issue availability

**For Issues:**
- Beginner-friendly labels
- Assignment status
- Comment activity
- Issue age and description quality
- Required skills assessment

## Examples

### Finding Projects

```
User: "I'm interested in Python web development, especially Flask or Django projects"

Agent: I found 5 great open source projects for you:

## flask-admin
**Repository:** flask-admin/flask-admin
**Description:** Simple and extensible administrative interface framework for Flask
**Language:** Python
**Stars:** ⭐ 5,521
**Open Issues:** 🔍 89
**Why it's great:** This project is perfect for learning Flask administration patterns and has a welcoming community with well-labeled beginner issues.
**Link:** https://github.com/flask-admin/flask-admin
...
```

### Analyzing Issues

```
User: "Analyze issues in microsoft/vscode"

Agent: ## Issues Analysis for microsoft/vscode

**Repository Description:** Visual Studio Code
**Language:** TypeScript
**Total Open Issues:** 5,234

### 🎯 Best Issues for New Contributors:

#### Issue #198234: Add keyboard shortcut for terminal clear
**Difficulty:** 3.2/10 ⭐
**Skills Needed:** TypeScript, VS Code Extensions
**Labels:** feature-request, terminal, good-first-issue
**Analysis:** This is an excellent beginner issue that involves adding a simple keyboard shortcut. The task is well-defined, requires minimal code changes, and helps you learn the VS Code contribution process.
**Link:** https://github.com/microsoft/vscode/issues/198234
...
```

### Getting Guidance

```
User: "Help me contribute to issue #198234 in microsoft/vscode"

Agent: # 🚀 Contribution Guide: Issue #198234

**Repository:** microsoft/vscode
**Issue:** Add keyboard shortcut for terminal clear
**Link:** https://github.com/microsoft/vscode/issues/198234
**Estimated Difficulty:** 3.2/10

## 📋 Detailed Guidance

This issue is asking you to add a keyboard shortcut that clears the terminal in VS Code. Here's how to approach it:

1. **Understanding the Request**: The issue wants a keyboard shortcut (like Ctrl+K) that clears the terminal content, similar to the `clear` command.

2. **Research First**: 
   - Look at existing terminal commands in VS Code
   - Check the keybinding system documentation
   - Find similar implementations for reference

3. **Step-by-Step Approach**:
   - Fork and clone the VS Code repository
   - Set up the development environment following their guide
   - Locate terminal-related code (likely in `src/vs/workbench/contrib/terminal/`)
   - Find where terminal commands are defined
   - Add your new clear command
   - Register the keyboard shortcut in the keybinding system
   - Test thoroughly

...
```

## Contributing

We welcome contributions! Please:

1. Fork the repository
2. Create a feature branch
3. Make your changes
4. Add tests if applicable  
5. Submit a pull request

## License

This project is licensed under the MIT License - see the LICENSE file for details.

## Acknowledgments

- Built with [Microsoft Agent Framework](https://github.com/microsoft/agent-framework)
- Uses [GitHub REST API](https://docs.github.com/en/rest)
- Powered by OpenAI/Azure OpenAI for intelligent analysis