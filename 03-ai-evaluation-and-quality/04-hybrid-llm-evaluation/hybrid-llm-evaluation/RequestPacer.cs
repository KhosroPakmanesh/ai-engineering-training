namespace HybridLlmEvaluation;

internal sealed class RequestPacer
{
    private readonly Dictionary<string, TimeSpan> _minimumIntervalTimeSpansDictionary;
    private readonly Dictionary<string, long> _lastAttemptTimestampLongsDictionary = new(StringComparer.Ordinal);
    private readonly TimeProvider _timeProvider;

    // Each caller opts in with the model IDs and intervals it needs.
    public RequestPacer(
        IReadOnlyDictionary<string, TimeSpan> minimumIntervalTimeSpansDictionary,
        TimeProvider? timeProvider = null)
    {
        _minimumIntervalTimeSpansDictionary = new(
            minimumIntervalTimeSpansDictionary,
            StringComparer.Ordinal);
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    // Use elapsed time so a wall-clock change cannot shorten the wait.
    public async Task WaitAsync(
        string modelString,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_minimumIntervalTimeSpansDictionary.TryGetValue(
                modelString,
                out TimeSpan minimumIntervalTimeSpan) || minimumIntervalTimeSpan <= TimeSpan.Zero)
        {
            return;
        }

        while (true)
        {
            TimeSpan remainingTimeSpan = TimeSpan.Zero;
            lock (_lastAttemptTimestampLongsDictionary)
            {
                cancellationToken.ThrowIfCancellationRequested();
                long timestampLong = _timeProvider.GetTimestamp();
                if (_lastAttemptTimestampLongsDictionary.TryGetValue(
                        modelString,
                        out long lastAttemptTimestampLong))
                {
                    remainingTimeSpan = minimumIntervalTimeSpan - _timeProvider.GetElapsedTime(
                        lastAttemptTimestampLong,
                        timestampLong);
                }

                if (remainingTimeSpan <= TimeSpan.Zero)
                {
                    _lastAttemptTimestampLongsDictionary[modelString] = timestampLong;
                    return;
                }
            }

            // Round up to the timer's millisecond precision, then check the interval again.
            int delayMillisecondsInt = (int)Math.Min(
                Math.Ceiling(remainingTimeSpan.TotalMilliseconds),
                int.MaxValue);
            await Task.Delay(
                TimeSpan.FromMilliseconds(delayMillisecondsInt),
                _timeProvider,
                cancellationToken);
        }
    }
}
