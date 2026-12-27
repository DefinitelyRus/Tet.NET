using GeminiWorker.Api;
using Xunit;

namespace GeminiWorker.Tests;

/// <summary>
/// Unit tests for <see cref="ApiServiceFactory"/>.
/// </summary>
public sealed class ApiHostTests
{
    /// <summary>
    /// Verifies that ApiServiceFactory wires Agent, BatchRunner, and Tools.
    /// </summary>
    [Fact]
    public void Create_WiresAgentBatchRunnerAndTools()
    {
        ApiServiceFactory factory = ApiServiceFactory.Create();

        Assert.NotNull(factory.Agent);
        Assert.NotNull(factory.BatchRunner);
        Assert.NotEmpty(factory.Tools);
    }
}
