using System.Text.Json;
using GeminiWorker.Core.Models;
using GeminiWorker.Tools.Git;
using Xunit;

namespace GeminiWorker.Tests;

/// <summary>
/// Unit tests for <see cref="GeminiWorker.Tools.Git"/> tools.
/// </summary>
public sealed class GitToolsTests
{
    /// <summary>
    /// Verifies that git_status runs in the current repository.
    /// </summary>
    [Fact]
    public async Task GitStatusTool_ReturnsBranchAndStatus()
    {
        GitStatusTool tool = new(Directory.GetCurrentDirectory());
        JsonElement args = JsonDocument.Parse("{}").RootElement;

        ToolExecutionResult result = await tool.ExecuteAsync(args);

        Assert.True(result.Success);
        Assert.Contains("##", result.Output);
    }

    /// <summary>
    /// Verifies that git_commit rejects an empty commit message.
    /// </summary>
    [Fact]
    public async Task GitCommitTool_RejectsEmptyMessage()
    {
        GitCommitTool tool = new(Directory.GetCurrentDirectory());
        JsonElement args = JsonDocument.Parse("{}").RootElement;

        ToolExecutionResult result = await tool.ExecuteAsync(args);

        Assert.False(result.Success);
        Assert.Contains("Missing message", result.ErrorMessage);
    }
}
