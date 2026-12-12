using Xunit;

namespace HybridLlmEvaluation;

public sealed class RequestPacerTests
{
    // A first attempt can start immediately for each model, and an unlisted model never waits.
    [Fact]
    public void Starts_each_model_on_its_own_schedule_and_leaves_unlisted_models_unpaced()
    {
        // Arrange
        using var cancellationTokenSource = new CancellationTokenSource();
        var requestPacer = new RequestPacer(new Dictionary<string, TimeSpan>
        {
            ["test/baseline"] = TimeSpan.FromHours(1),
            ["test/candidate"] = TimeSpan.FromHours(1)
        });

        // Act
        Task baselineTask = requestPacer.WaitAsync(
            "test/baseline",
            cancellationTokenSource.Token);
        Task candidateTask = requestPacer.WaitAsync(
            "test/candidate",
            cancellationTokenSource.Token);
        Task unlistedFirstTask = requestPacer.WaitAsync(
            "test/judge",
            cancellationTokenSource.Token);
        Task unlistedSecondTask = requestPacer.WaitAsync(
            "test/judge",
            cancellationTokenSource.Token);
        cancellationTokenSource.Cancel();

        // Assert
        Assert.True(baselineTask.IsCompletedSuccessfully);
        Assert.True(candidateTask.IsCompletedSuccessfully);
        Assert.True(unlistedFirstTask.IsCompletedSuccessfully);
        Assert.True(unlistedSecondTask.IsCompletedSuccessfully);
    }
}
