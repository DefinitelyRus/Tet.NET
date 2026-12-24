using System.Text.Json;
using GeminiWorker.Core.Helpers;
using GeminiWorker.Core.Models;
using GeminiWorker.Core.Processes;
using GeminiWorker.Tools.FileSystem;
using GeminiWorker.Tools.Shell;

namespace GeminiWorker.Tests;

/// <summary>
/// Integration tests for shell and filesystem tools.
/// </summary>
public sealed class ShellAndFileSystemToolsTests
{
    #region Tests

    /// <summary>
    /// Verifies write, read, list, and search tools work together.
    /// </summary>
    [Fact]
    public async Task FileSystemTools_WriteReadListSearch_Succeed()
    {
        string tempDir = Path.Combine(
            Path.GetTempPath(),
            $"gw-fs-{Guid.NewGuid():N}"
        );
        Directory.CreateDirectory(tempDir);

        try
        {
            string filePath = Path.Combine(tempDir, "sample.txt");
            string writeJson = JsonSerializer.Serialize(
                new Dictionary<string, object>
                {
                    ["path"] = filePath,
                    ["content"] = "alpha\nbeta marker\ngamma"
                }
            );

            FileWriteTool writeTool = new();
            ToolExecutionResult writeRes = await writeTool.ExecuteAsync(
                JsonSchemaHelper.ParseSchema(writeJson)
            );
            Assert.True(writeRes.Success);

            string readJson = JsonSerializer.Serialize(
                new Dictionary<string, object>
                {
                    ["path"] = filePath,
                    ["startLine"] = 2,
                    ["endLine"] = 2
                }
            );
            FileReadTool readTool = new();
            ToolExecutionResult readRes = await readTool.ExecuteAsync(
                JsonSchemaHelper.ParseSchema(readJson)
            );
            Assert.True(readRes.Success);
            Assert.Equal("2: beta marker", readRes.Output);

            DirectoryListTool listTool = new(tempDir);
            ToolExecutionResult listRes = await listTool.ExecuteAsync(
                JsonSchemaHelper.ParseSchema("{}")
            );
            Assert.True(listRes.Success);
            Assert.Contains("sample.txt", listRes.Output);

            string searchJson = JsonSerializer.Serialize(
                new Dictionary<string, object>
                {
                    ["query"] = "marker",
                    ["path"] = tempDir
                }
            );
            FileSearchTool searchTool = new(tempDir);
            ToolExecutionResult searchRes = await searchTool.ExecuteAsync(
                JsonSchemaHelper.ParseSchema(searchJson)
            );
            Assert.True(searchRes.Success);
            Assert.Contains("sample.txt:2: beta marker", searchRes.Output);
        }

        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    /// <summary>
    /// Verifies shell_execute captures output from a harmless echo command.
    /// </summary>
    [Fact]
    public async Task ShellExecuteTool_Echo_ReturnsOutput()
    {
        ProcessRunner runner = new();
        ShellExecuteTool shellTool = new(runner, defaultTimeoutSeconds: 15);
        string argsJson = JsonSerializer.Serialize(
            new Dictionary<string, object>
            {
                ["command"] = "echo hello-worker"
            }
        );

        ToolExecutionResult result = await shellTool.ExecuteAsync(
            JsonSchemaHelper.ParseSchema(argsJson)
        );

        Assert.True(result.Success);
        Assert.Contains("hello-worker", result.Output);
    }

    #endregion
}
