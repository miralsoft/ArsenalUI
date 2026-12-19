using ArsenalUI.Core.Typography;
using Xunit;

namespace ArsenalUI.Core.Tests.Text;

public class TypeSizesTests
{
    [Fact]
    public void The_body_follows_Dalamud_times_the_scale_and_the_rest_keeps_its_proportion()
    {
        var sizes = TypeSizes.Derive(16f, 1f, 14f, 12f, 16f, 19f, 26f);

        Assert.Equal(16f, sizes.Body);
        Assert.Equal(18.3f, sizes.Heading);
        Assert.Equal(21.7f, sizes.Title);
        Assert.Equal(29.7f, sizes.Display);
    }

    [Fact]
    public void Captions_never_drop_below_the_readable_minimum()
    {
        var sizes = TypeSizes.Derive(12f, 1f, 14f, 10f, 16f, 19f, 26f);

        Assert.Equal(TypeSizes.ReadableMinimum, sizes.Small);
    }

    [Fact]
    public void The_scale_moves_every_role()
    {
        var plain = TypeSizes.Derive(16f, 1f, 14f, 12f, 16f, 19f, 26f);
        var larger = TypeSizes.Derive(16f, 1.08f, 14f, 12f, 16f, 19f, 26f);

        Assert.True(larger.Body > plain.Body);
        Assert.True(larger.Small >= plain.Small);
        Assert.True(larger.Heading > plain.Heading);
    }
}
