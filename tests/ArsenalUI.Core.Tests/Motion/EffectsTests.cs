using ArsenalUI.Core.Colors;
using ArsenalUI.Core.Motion;
using Xunit;

namespace ArsenalUI.Core.Tests.Motion;

public class EffectsTests
{
    [Fact]
    public void A_new_item_starts_at_its_target_and_then_moves_by_time_not_by_frames()
    {
        var table = new AnimationTable(8);
        Assert.Equal(0f, table.Step(7, 0f, 0.0, 0.016f, 0.2f, false));

        // Half the duration in one long frame or in ten short ones ends in the same place.
        Assert.Equal(0.5f, table.Step(7, 1f, 1.0, 0.1f, 0.2f, false), 3);

        var other = new AnimationTable(8);
        other.Step(9, 0f, 0.0, 0.016f, 0.2f, false);
        var value = 0f;
        for (var i = 0; i < 10; i++)
        {
            value = other.Step(9, 1f, 1.0 + (i * 0.01), 0.01f, 0.2f, false);
        }

        Assert.Equal(0.5f, value, 3);
    }

    [Fact]
    public void Reduced_motion_jumps_to_the_target()
    {
        var table = new AnimationTable(8);
        table.Step(3, 0f, 0.0, 0.016f, 0.2f, false);
        Assert.Equal(1f, table.Step(3, 1f, 0.1, 0.016f, 0.2f, reducedMotion: true));
    }

    [Fact]
    public void A_full_table_reuses_stale_entries_and_never_throws()
    {
        var table = new AnimationTable(4);
        for (uint key = 1; key <= 4; key++)
        {
            table.Step(key, 0f, 0.0, 0.016f, 0.2f, false);
        }

        // All slots are taken and fresh: a fifth item simply does not animate.
        Assert.Equal(1f, table.Step(5, 1f, 0.5, 0.016f, 0.2f, false));

        // Three seconds later the old ones are stale and the fifth gets a slot.
        table.Step(5, 0f, 3.0, 0.016f, 0.2f, false);
        Assert.True(table.Step(5, 1f, 3.1, 0.1f, 0.2f, false) is > 0.4f and < 0.6f);
    }

    [Theory]
    [InlineData("embers")]
    [InlineData("shards")]
    [InlineData("bubbles")]
    [InlineData("dust")]
    public void Particles_are_deterministic_and_stay_inside_their_area(string kind)
    {
        for (var i = 0; i < ParticleField.MaxCount; i++)
        {
            for (var t = 0.0; t < 60.0; t += 1.7)
            {
                var p = ParticleField.Sample(kind, i, t);
                Assert.NotNull(p);
                Assert.Equal(p, ParticleField.Sample(kind, i, t));
                Assert.InRange(p.Value.Position.X, 0f, 1f);
                Assert.InRange(p.Value.Position.Y, 0f, 1f);
                Assert.InRange(p.Value.Alpha, 0f, 1f);
                Assert.InRange(p.Value.Size, 0f, 1f);
            }
        }
    }

    [Fact]
    public void No_particles_for_none_or_an_unknown_kind_and_a_count_from_density()
    {
        Assert.Null(ParticleField.Sample("none", 0, 1.0));
        Assert.Null(ParticleField.Sample("sparkles", 0, 1.0));
        Assert.Equal(0, ParticleField.Count(0f));
        Assert.Equal(ParticleField.MaxCount, ParticleField.Count(2f));
    }

    [Fact]
    public void Packed_colours_blend_per_channel_and_fade_their_alpha()
    {
        Assert.Equal(0xFF000000u, PackedColor.Lerp(0xFF000000u, 0xFFFFFFFFu, 0f));
        Assert.Equal(0xFFFFFFFFu, PackedColor.Lerp(0xFF000000u, 0xFFFFFFFFu, 1f));
        Assert.Equal(0xFF808080u, PackedColor.Lerp(0xFF000000u, 0xFFFFFFFFu, 0.5f));
        Assert.Equal(0x80123456u, PackedColor.Fade(0xFF123456u, 0.5f + (0.5f / 255f)));
    }
}
