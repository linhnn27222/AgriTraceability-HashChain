using AgriTraceability.Infrastructure.Stage4;

namespace AgriTraceability.UnitTests.Stage4;

public sealed class LateEventBoundaryTests
{
    [Fact]
    public void Difference_below_24_hours_is_not_late()
    {
        var recordedAt = new DateTimeOffset(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);
        var eventTime = recordedAt.AddHours(-24).AddTicks(1);

        Assert.False(LateEventService.IsLateEvent(recordedAt, eventTime));
    }

    [Fact]
    public void Difference_exactly_24_hours_is_not_late()
    {
        var recordedAt = new DateTimeOffset(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);
        var eventTime = recordedAt.AddHours(-24);

        Assert.False(LateEventService.IsLateEvent(recordedAt, eventTime));
    }

    [Fact]
    public void Difference_above_24_hours_is_late()
    {
        var recordedAt = new DateTimeOffset(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);
        var eventTime = recordedAt.AddHours(-24).AddTicks(-1);

        Assert.True(LateEventService.IsLateEvent(recordedAt, eventTime));
    }
}
