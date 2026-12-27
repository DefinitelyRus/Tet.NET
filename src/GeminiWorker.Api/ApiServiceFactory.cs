using GeminiWorker.Agent;
using GeminiWorker.Agent.Abstractions;
using GeminiWorker.Agent.Clients;
using GeminiWorker.Agent.Services;
using GeminiWorker.Core.Abstractions;
using GeminiWorker.Core.Configuration;
using GeminiWorker.Core.Models;
using GeminiWorker.Core.Processes;
using GeminiWorker.Core.Safety;
using GeminiWorker.Tools.FileSystem;
using GeminiWorker.Tools.Git;
using GeminiWorker.Tools.Hid;
using GeminiWorker.Tools.Shell;
using GeminiWorker.Tools.WebSearch.Abstractions;
using GeminiWorker.Tools.WebSearch.Providers;
using GeminiWorker.Tools.WebSearch.Tools;

namespace GeminiWorker.Api;

/// <summary>
/// Wires worker agent services and tools for the HTTP API host.
/// </summary>
public sealed class ApiServiceFactory
{
    private sealed class NonInteractivePrompt : IConfirmationPrompt
    {
        public Task<bool> ConfirmAsync(
            string toolName,
            string actionSummary,
            CancellationToken ct = default
        ) => Task.FromResult(false);
    }

    /// <summary>
    /// Configured worker agent orchestrator.
    /// </summary>
    public IWorkerAgent Agent { get; }

    /// <summary>
    /// Concurrent batch task runner.
    /// </summary>
    public BatchWorkerRunner BatchRunner { get; }

    /// <summary>
    /// All registered worker capability tools.
    /// </summary>
    public IReadOnlyList<IWorkerTool> Tools { get; }

    private ApiServiceFactory(
        IWorkerAgent agent,
        BatchWorkerRunner batchRunner,
        IReadOnlyList<IWorkerTool> tools
    )
    {
        Agent = agent;
        BatchRunner = batchRunner;
        Tools = tools;
    }

    /// <summary>
    /// Creates a wired <see cref="ApiServiceFactory"/> instance.
    /// </summary>
    /// <param name="configPath">Optional path to worker-config.json.</param>
    /// <returns>Initialized API service factory.</returns>
    public static ApiServiceFactory Create(string? configPath = null)
    {
        JsonConfigLoader configLoader = new();
        WorkerConfig config = configLoader.Load(configPath);
        MarkdownPersonalityLoader personalityLoader = new();
        JsonApiKeyStoreLoader keyStoreLoader = new();

        PatternSafetyPolicy safetyPolicy = new(
            config,
            new NonInteractivePrompt()
        );

        ProcessRunner processRunner = new();
        HttpClient httpClient = new();
        IReadOnlyList<IWorkerTool> tools = BuildTools(
            config,
            keyStoreLoader,
            processRunner,
            httpClient
        );

        GoogleGenAiClientAdapter adapter = new();
        WorkerAgent agent = new(
            adapter,
            tools,
            safetyPolicy,
            personalityLoader,
            config,
            keyStoreLoader
        );
        BatchWorkerRunner batchRunner = new(agent);

        return new ApiServiceFactory(agent, batchRunner, tools);
    }

    private static IReadOnlyList<IWorkerTool> BuildTools(
        WorkerConfig config,
        IApiKeyStoreLoader keyStoreLoader,
        IProcessRunner processRunner,
        HttpClient httpClient
    )
    {
        string workDir = Directory.GetCurrentDirectory();
        string? serperKey = keyStoreLoader.ResolveKey(
            "serper",
            explicitPath: config.ApiKeysPath
        );
        string? firecrawlKey = keyStoreLoader.ResolveKey(
            "firecrawl",
            explicitPath: config.ApiKeysPath
        );
        string? geminiKey = keyStoreLoader.ResolveKey(
            "gemini",
            explicitPath: config.ApiKeysPath
        );

        SerperSearchProvider serper = new(httpClient, serperKey);
        FirecrawlSearchProvider firecrawl = new(httpClient, firecrawlKey);
        GeminiGroundingSearchProvider grounding = new(
            config.DefaultModel,
            geminiKey
        );
        List<IWebSearchProvider> providers = [serper, grounding, firecrawl];

        return
        [
            new ShellExecuteTool(
                processRunner,
                config.DefaultTimeoutSeconds,
                workDir
            ),
            new FileReadTool(),
            new DirectoryListTool(workDir),
            new FileSearchTool(workDir),
            new FileWriteTool(),
            new WebSearchTool(providers),
            new WebCrawlTool(new ProgrammaticWebCrawler(httpClient), firecrawl),
            new HidEmulationTool(
                processRunner,
                new AhkLocator(config.AutoHotkeyPath)
            ),
            new GitStatusTool(workDir),
            new GitDiffTool(workDir),
            new GitCommitTool(workDir)
        ];
    }
}
