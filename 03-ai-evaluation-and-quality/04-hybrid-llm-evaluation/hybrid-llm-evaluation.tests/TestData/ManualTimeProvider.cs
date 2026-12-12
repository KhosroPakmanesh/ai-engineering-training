using System.Threading.Channels;

namespace HybridLlmEvaluation;

internal sealed class ManualTimeProvider : TimeProvider
{
    private readonly Channel<(TimeSpan DelayTimeSpan, Action AdvanceAction)> _scheduledDelaysChannel =
        Channel.CreateUnbounded<(TimeSpan, Action)>();
    private long _timestampLong;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override long GetTimestamp()
    {
        return Interlocked.Read(ref _timestampLong);
    }

    // Let the test inspect the pending wait before moving the clock and waking the request.
    public override ITimer CreateTimer(
        TimerCallback timerCallback,
        object? stateObject,
        TimeSpan dueTimeSpan,
        TimeSpan periodTimeSpan)
    {
        ITimer iTimer = base.CreateTimer(
            timerCallback,
            stateObject,
            Timeout.InfiniteTimeSpan,
            Timeout.InfiniteTimeSpan);
        _scheduledDelaysChannel.Writer.TryWrite((
            dueTimeSpan,
            () =>
            {
                Interlocked.Add(
                    ref _timestampLong,
                    dueTimeSpan.Ticks);
                timerCallback(stateObject);
            }
        ));
        return iTimer;
    }

    public ValueTask<(TimeSpan DelayTimeSpan, Action AdvanceAction)> ReadDelayAsync(CancellationToken cancellationToken)
    {
        return _scheduledDelaysChannel.Reader.ReadAsync(cancellationToken);
    }
}
