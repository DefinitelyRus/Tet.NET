using TetNet.Agent;
using TetNet.Agent.Abstractions;
using TetNet.Agent.Clients;
using TetNet.Cli.Parsing;
using TetNet.Core.Abstractions;
using TetNet.Core.Configuration;
using TetNet.Core.Models;
using TetNet.Core.Processes;
using TetNet.Core.Safety;
using TetNet.Tools.FileSystem;
using TetNet.Tools.Git;
using TetNet.Tools.Hid;
using TetNet.Tools.Shell;
using TetNet.Tools.WebSearch.Abstractions;
using TetNet.Tools.WebSearch.Providers;
using TetNet.Tools.WebSearch.Tools;

namespace TetNet.Cli.Composition;

/// <summary>
/// Wires all worker agent services, configuration, and tool capabilities.
/// </summary>
public sealed class WorkerServiceFactory
{
    #region Properties

    /// <summary>
    /// Active loaded worker configuration.
    /// </summary>
    public WorkerConfig Config { get; }

    /// <summary>
    /// Personality preset loader instance.
    /// </summary>
    public IPersonalityLoader PersonalityLoader { get; }

    /// <summary>
    /// API key store loader instance.
    /// </summary>
    public IApiKeyStoreLoader KeyStoreLoader { get; }

    /// <summary>
    /// Safety policy evaluating checked tools.
    /// </summary>
    public ISafetyPolicy SafetyPolicy { get; }

    /// <summary>
    /// All registered worker capability tools.
    /// </summary>
    public IReadOnlyList<IWorkerTool> Tools { get; }

    /// <summary>
    /// Configured worker agent orchestrator.
    /// </summary>
    public IWorkerAgent Agent { get; }

    #endregion

    #region Constructors

    private WorkerServiceFactory(
        WorkerConfig config,
        IPersonalityLoader personalityLoader,
        IApiKeyStoreLoader keyStoreLoader,
        ISafetyPolicy safetyPolicy,
        IReadOnlyList<IWorkerTool> tools,
        IWorkerAgent agent
    )
    {
        Config = config;
        PersonalityLoader = personalityLoader;
        KeyStoreLoader = keyStoreLoader;
        SafetyPolicy = safetyPolicy;
        Tools = tools;
        Agent = agent;
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Builds a wired <see cref="WorkerServiceFactory"/> from CLI options.
    /// </summary>
    /// <param name="options">Parsed command-line options.</param>
    /// <returns>Initialized service composition root.</returns>
    public static WorkerServiceFactory Create(CliOptions options)
    {
        JsonConfigLoader configLoader = new();
        WorkerConfig config = configLoader.Load(options.ConfigPath);
        if (!string.IsNullOrWhiteSpace(options.ApiKeysPath))
        {
            config.ApiKeysPath = options.ApiKeysPath;
        }

        MarkdownPersonalityLoader personalityLoader = new();
        JsonApiKeyStoreLoader keyStoreLoader = new();

        bool nonInteractive = options.McpMode || options.JsonOutput;
        ConsoleConfirmationPrompt prompt = new(nonInteractive);
        PatternSafetyPolicy safetyPolicy = new(config, prompt);

        ProcessRunner processRunner = new();
        HttpClient httpClient = new();
        IReadOnlyList<IWorkerTool> tools = BuildTools(
            config,
            options,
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

        WorkerServiceFactory factory = new(
            config,
            personalityLoader,
            keyStoreLoader,
            safetyPolicy,
            tools,
            agent
        );
        return factory;
    }

    #endregion

    #region Private Helpers

    private static IReadOnlyList<IWorkerTool> BuildTools(
        WorkerConfig config,
        CliOptions options,
        IApiKeyStoreLoader keyStoreLoader,
        ProcessRunner processRunner,
        HttpClient httpClient
    )
    {
        string? workDir = options.WorkingDirectory;
        ShellExecuteTool shellTool = new(
            processRunner,
            config.DefaultTimeoutSeconds,
            workDir
        );
        FileReadTool readTool = new();
        DirectoryListTool listTool = new(workDir);
        FileSearchTool searchTool = new(workDir);
        FileWriteTool writeTool = new();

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
            options.ApiKeyId,
            config.ApiKeysPath
        );

        SerperSearchProvider serper = new(httpClient, serperKey);
        FirecrawlSearchProvider firecrawl = new(httpClient, firecrawlKey);
        string groundingModel = options.Model ?? config.DefaultModel;
        GeminiGroundingSearchProvider grounding = new(
            groundingModel,
            geminiKey
        );
        List<IWebSearchProvider> providers = [serper, grounding, firecrawl];
        WebSearchTool webSearchTool = new(providers);

        ProgrammaticWebCrawler crawler = new(httpClient);
        WebCrawlTool webCrawlTool = new(crawler, firecrawl);

        AhkLocator ahkLocator = new(config.AutoHotkeyPath);
        HidEmulationTool hidTool = new(processRunner, ahkLocator);

        string gitDir = options.WorkingDirectory
            ?? Directory.GetCurrentDirectory();
        GitStatusTool gitStatusTool = new(gitDir);
        GitDiffTool gitDiffTool = new(gitDir);
        GitCommitTool gitCommitTool = new(gitDir);

        List<IWorkerTool> tools =
        [
            shellTool,
            readTool,
            listTool,
            searchTool,
            writeTool,
            webSearchTool,
            webCrawlTool,
            hidTool,
            gitStatusTool,
            gitDiffTool,
            gitCommitTool
        ];
        return tools;
    }

    #endregion
}
