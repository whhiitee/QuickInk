using QuickInk.Core.Services;

namespace QuickInk.Tests;

public sealed class ExamTimerTests
{
    [Fact]
    public void StartPauseResetAndDisplay_WorkWithClock()
    {
        var now = new DateTimeOffset(2026, 6, 1, 10, 0, 0, TimeSpan.Zero);
        var timer = new ExamTimer(() => now);

        Assert.False(timer.IsRunning);
        Assert.Equal(TimeSpan.Zero, timer.Elapsed);

        timer.Start();
        Assert.True(timer.IsRunning);
        now = now.AddSeconds(10);
        Assert.Equal(TimeSpan.FromSeconds(10), timer.Elapsed);

        timer.Pause();
        Assert.False(timer.IsRunning);
        now = now.AddSeconds(5);
        Assert.Equal(TimeSpan.FromSeconds(10), timer.Elapsed);

        Assert.Equal(TimeSpan.FromSeconds(50), timer.GetDisplayTime(1));
        Assert.Equal(TimeSpan.FromSeconds(10), timer.GetDisplayTime(0));

        timer.Reset();
        Assert.False(timer.IsRunning);
        Assert.Equal(TimeSpan.Zero, timer.Elapsed);
    }

    [Fact]
    public void FormatClock_FormatsPositiveAndNegativeDurations()
    {
        Assert.Equal("1:02:05", ExamTimer.FormatClock(TimeSpan.FromSeconds(3725)));
        Assert.Equal("-0:00:05", ExamTimer.FormatClock(TimeSpan.FromSeconds(-5)));
        Assert.Equal("0:00:00", ExamTimer.FormatClock(TimeSpan.Zero));
    }
}
