using ArsenalUI.Core.Motion;
using Xunit;

namespace ArsenalUI.Core.Tests.Motion;

public class MotionTests
{
    [Theory]
    [InlineData(EasingKind.Linear)]
    [InlineData(EasingKind.OutCubic)]
    [InlineData(EasingKind.InOutSine)]
    public void Every_curve_starts_at_zero_ends_at_one_and_clamps(EasingKind kind)
    {
        Assert.Equal(0f, Easing.Apply(kind, 0f), 5);
        Assert.Equal(1f, Easing.Apply(kind, 1f), 5);
        Assert.Equal(0f, Easing.Apply(kind, -3f), 5);
        Assert.Equal(1f, Easing.Apply(kind, 7f), 5);
    }

    [Theory]
    [InlineData(EasingKind.Linear)]
    [InlineData(EasingKind.OutCubic)]
    [InlineData(EasingKind.InOutSine)]
    public void Every_curve_only_moves_forward(EasingKind kind)
    {
        var previous = 0f;
        for (var i = 1; i <= 100; i++)
        {
            var value = Easing.Apply(kind, i / 100f);
            Assert.True(value >= previous);
            previous = value;
        }
    }

    [Fact]
    public void Progress_comes_from_elapsed_time_and_a_zero_duration_is_done_at_once()
    {
        Assert.Equal(0.5f, Easing.Progress(10.5, 10.0, 1f, EasingKind.Linear), 5);
        Assert.Equal(1f, Easing.Progress(10.0, 10.0, 0f));
    }

    [Fact]
    public void The_glint_runs_once_per_interval_and_is_absent_in_between()
    {
        var schedule = new GlintSchedule(IntervalSeconds: 10f, DurationSeconds: 2f);

        Assert.NotNull(schedule.Position(0.5, reducedMotion: false));
        Assert.Null(schedule.Position(5.0, reducedMotion: false));
        Assert.NotNull(schedule.Position(10.5, reducedMotion: false));
        Assert.Equal(schedule.Position(1.0, false), schedule.Position(31.0, false));
    }

    [Fact]
    public void The_glint_moves_across_from_zero_to_one()
    {
        var schedule = new GlintSchedule(10f, 2f);
        Assert.Equal(0f, schedule.Position(0.0, false)!.Value, 4);
        Assert.True(schedule.Position(1.9, false) > 0.9f);
    }

    [Fact]
    public void An_offset_shifts_the_schedule_so_two_windows_do_not_flash_together()
    {
        var a = new GlintSchedule(10f, 2f);
        var b = new GlintSchedule(10f, 2f, OffsetSeconds: 5f);
        Assert.NotNull(a.Position(1.0, false));
        Assert.Null(b.Position(1.0, false));
        Assert.NotNull(b.Position(6.0, false));
    }

    [Fact]
    public void Reduced_motion_switches_the_glint_off()
    {
        Assert.Null(new GlintSchedule(10f, 2f).Position(0.5, reducedMotion: true));
    }
}
