namespace PhotoChronicles.UI.State;

/// <summary>Limits screen updates: small files are handled much faster than anyone can see.</summary>
internal sealed class ThrottledProgress<T>(TimeProvider timeProvider, Func<T, bool> isLast, Action<T> show) : IProgress<T>
{
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(100);

    private long? _lastReport;

    public void Report(T value)
    {
        if (!isLast(value) && _lastReport is { } last && timeProvider.GetElapsedTime(last) < Interval)
        {
            return;
        }

        _lastReport = timeProvider.GetTimestamp();
        show(value);
    }
}
