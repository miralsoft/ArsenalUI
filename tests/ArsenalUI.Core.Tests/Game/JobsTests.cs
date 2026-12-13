using ArsenalUI.Core.Game;
using Xunit;

namespace ArsenalUI.Core.Tests.Game;

public class JobsTests
{
    [Fact]
    public void Ids_and_abbreviations_are_unique_across_jobs_and_base_classes()
    {
        var all = Jobs.All.Concat(Jobs.BaseClasses).ToList();
        Assert.Equal(all.Count, all.Select(j => j.Id).Distinct().Count());
        Assert.Equal(all.Count, all.Select(j => j.Abbreviation).Distinct().Count());
        Assert.All(all, j => Assert.Equal(3, j.Abbreviation.Length));
    }

    [Fact]
    public void Every_role_has_its_jobs_and_the_land_has_three()
    {
        Assert.Equal(4, Jobs.All.Count(j => j.Role == JobRole.Tank));
        Assert.Equal(4, Jobs.All.Count(j => j.Role == JobRole.Healer));
        Assert.Equal(8, Jobs.All.Count(j => j.Role == JobRole.Crafter));
        Assert.Equal(3, Jobs.All.Count(j => j.Role == JobRole.Gatherer));
        Assert.DoesNotContain(Jobs.All, j => j.IsBaseClass);
    }

    [Fact]
    public void A_job_knows_its_icon_and_its_name_per_language()
    {
        var fisher = Jobs.Find(18)!;
        Assert.Equal("FSH", fisher.Abbreviation);
        Assert.Equal(62118u, fisher.IconId);
        Assert.Equal("Fischer", fisher.Name("de"));
        Assert.Equal("Fisher", fisher.Name("en"));
        Assert.Equal("Fisher", fisher.Name("fr"));
        Assert.Null(Jobs.Find(999));
    }
}
