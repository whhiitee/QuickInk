namespace QuickInk.Core.Services;

/// <summary>
/// Exam countdown / stopwatch timer with injectable clock for deterministic testing.
/// </summary>
public sealed class ExamTimer
{
    private readonly Func<DateTimeOffset> _clock;
    private TimeSpan _accumulated;
    private DateTimeOffset? _startedAt;

    public ExamTimer(Func<DateTimeOffset>? clock = null)
    {
        _clock = clock ?? (() => DateTimeOffset.UtcNow);
    }

    public bool IsRunning => _startedAt.HasValue;

    public TimeSpan Elapsed => _startedAt.HasValue
        ? _accumulated + (_clock() - _startedAt.Value)
        : _accumulated;

    public void Start()
    {
        if (_startedAt.HasValue)
            return;
        _startedAt = _clock();
    }

    public void Pause()
    {
        if (!_startedAt.HasValue)
            return;
        _accumulated += _clock() - _startedAt.Value;
        _startedAt = null;
    }

    public void Toggle()
    {
        if (IsRunning)
            Pause();
        else
            Start();
    }

    public void Reset()
    {
        _startedAt = null;
        _accumulated = TimeSpan.Zero;
    }

    public TimeSpan GetDisplayTime(int durationMinutes) =>
        durationMinutes > 0
            ? TimeSpan.FromMinutes(durationMinutes) - Elapsed
            : Elapsed;

    public static string FormatClock(TimeSpan t)
    {
        var negative = t < TimeSpan.Zero;
        var abs = negative ? t.Duration() : t;
        var totalHours = (int)abs.TotalHours;
        var text = $"{totalHours}:{abs.Minutes:D2}:{abs.Seconds:D2}";
        return negative ? "-" + text : text;
    }
}
