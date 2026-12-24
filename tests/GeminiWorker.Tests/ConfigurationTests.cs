using GeminiWorker.Core.Configuration;
using GeminiWorker.Core.Models;

namespace GeminiWorker.Tests;

/// <summary>
/// Unit tests for config and personality loaders.
/// </summary>
public sealed class ConfigurationTests
{
    #region Tests

    /// <summary>
    /// Verifies JSON config values deserialize accurately.
    /// </summary>
    [Fact]
    public void JsonConfigLoader_LoadsExplicitFile()
    {
        string tempFile = Path.GetTempFileName();
        try
        {
            string json = """
                {
                  "defaultModel": "gemini-2.5-pro",
                  "defaultPersonality": "coder",
                  "maxIterations": 8
                }
                """;
            File.WriteAllText(tempFile, json);

            JsonConfigLoader loader = new();
            WorkerConfig config = loader.Load(tempFile);

            Assert.Equal("gemini-2.5-pro", config.DefaultModel);
            Assert.Equal("coder", config.DefaultPersonality);
            Assert.Equal(8, config.MaxIterations);
        }

        finally
        {
            if (File.Exists(tempFile)) File.Delete(tempFile);
        }
    }

    /// <summary>
    /// Verifies Markdown personality files are listed and loaded.
    /// </summary>
    [Fact]
    public void MarkdownPersonalityLoader_ListsAndLoadsPresets()
    {
        string tempDir = Path.Combine(
            Path.GetTempPath(),
            $"gw-pers-{Guid.NewGuid():N}"
        );
        Directory.CreateDirectory(tempDir);

        try
        {
            string presetPath = Path.Combine(tempDir, "tester.md");
            File.WriteAllText(presetPath, "Stay brief and accurate.");

            MarkdownPersonalityLoader loader = new(tempDir);
            IReadOnlyList<string> names = loader.ListNames();
            PersonalityProfile profile = loader.Load("tester");

            Assert.Contains("tester", names);
            Assert.Equal("tester", profile.Name);
            Assert.Equal("Stay brief and accurate.", profile.SystemInstruction);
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
    /// Verifies multiple keys per platform resolve by default or explicit ID.
    /// </summary>
    [Fact]
    public void JsonApiKeyStoreLoader_ResolvesMultipleKeysForSamePlatform()
    {
        string tempFile = Path.GetTempFileName();
        try
        {
            string json = """
                {
                  "entries": [
                    {
                      "id": "gemini-work",
                      "name": "Work Gemini",
                      "platform": "gemini",
                      "description": "Work PAYG key",
                      "apiKey": "key-work",
                      "isDefault": false
                    },
                    {
                      "id": "gemini-personal",
                      "name": "Personal Gemini",
                      "platform": "gemini",
                      "description": "Personal PAYG key",
                      "apiKey": "key-personal",
                      "isDefault": true
                    }
                  ]
                }
                """;
            File.WriteAllText(tempFile, json);

            JsonApiKeyStoreLoader loader = new();
            string? defaultKey = loader.ResolveKey("gemini", null, tempFile);
            string? workKey = loader.ResolveKey(
                "gemini",
                "gemini-work",
                tempFile
            );

            Assert.Equal("key-personal", defaultKey);
            Assert.Equal("key-work", workKey);
        }

        finally
        {
            if (File.Exists(tempFile)) File.Delete(tempFile);
        }
    }

    #endregion
}
