using Swarm.Agent;
using Swarm.Agent.Abstractions;
using Swarm.Agent.Clients;
using Swarm.Agent.Services;
using Swarm.Core.Abstractions;
using Swarm.Core.Configuration;
using Swarm.Core.Models;
using Swarm.Core.Processes;
using Swarm.Core.Safety;
using Swarm.Tools.FileSystem;
using Swarm.Tools.Git;
using Swarm.Tools.Hid;
using Swarm.Tools.Shell;
using Swarm.Tools.WebSearch.Abstractions;
using Swarm.Tools.WebSearch.Providers;
using Swarm.Tools.WebSearch.Tools;

namespace Swarm.Api;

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
    /// <param name="envPath">Optional path to .env file.</param>
    /// <returns>Initialized API service factory.</returns>
    public static ApiServiceFactory Create(
        string? configPath = null,
        string? envPath = null
    )
    {
        JsonConfigLoader configLoader = new();
        WorkerConfig config = configLoader.Load(configPath);
        MarkdownPersonalityLoader personalityLoader = new();
        EnvApiKeyStoreLoader keyStoreLoader = new();
        if (!string.IsNullOrWhiteSpace(envPath))
        {
            keyStoreLoader.Load(envPath);
        }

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
