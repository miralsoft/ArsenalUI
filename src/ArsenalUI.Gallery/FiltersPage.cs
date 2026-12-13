using System.Numerics;
using ArsenalUI.Core.Game;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace ArsenalUI.Gallery;

/// <summary>Filters with icons: jobs, chips with counts, one-of chips, three-way chips, a multi-select, and the filters in force.</summary>
internal sealed class FiltersPage
{
    private static readonly FilterOption[] Places =
    [
        new("Ocean", FontAwesomeIcon.Water) { Count = 412 },
        new("River", FontAwesomeIcon.Stream) { Count = 288 },
        new("Lake", FontAwesomeIcon.Tint) { Count = 196 },
        new("Sky", FontAwesomeIcon.Cloud) { Count = 61 },
        new("Lava", FontAwesomeIcon.Fire) { Count = 23 },
    ];

    private static readonly FilterOption[] Views =
    [
        new("All", FontAwesomeIcon.List),
        new("Available now", FontAwesomeIcon.Clock),
        new("Favourites", FontAwesomeIcon.Star),
    ];

    private static readonly FilterOption[] Traits =
    [
        new("Caught", FontAwesomeIcon.Check),
        new("Big fish", FontAwesomeIcon.Fish),
        new("Collectable", FontAwesomeIcon.Gem),
        new("Needs Intuition", FontAwesomeIcon.Eye),
    ];

    private static readonly FilterOption[] Baits =
    [
        new("Versatile Lure", null, 27023) { Count = 120 },
        new("Lugworm", null, 27002) { Count = 34 },
        new("Pill Bug", null, 27004) { Count = 18 },
        new("Glowworm", null, 27018) { Count = 9 },
        new("Heavy Steel Jig", null, 27010) { Count = 7 },
        new("Brute Leech", null, 27030) { Count = 3 },
    ];

    private readonly HashSet<uint> jobs = [18];
    private readonly bool[] places = new bool[Places.Length];
    private readonly FilterState[] traits = [FilterState.Exclude, FilterState.Any, FilterState.Include, FilterState.Any];
    private readonly bool[] baits = new bool[Baits.Length];
    private int view;

    public void Draw(ArFrame ar)
    {
        ar.Display("Filters", "Jobs as icons, chips with icons and counts, one-of and three-way chips, a multi-select, and the filters in force.");

        var active = ActiveLabels();
        var removed = ar.ActiveFilters("active", active.Labels);
        if (removed == -2)
        {
            ClearAll();
        }
        else if (removed >= 0)
        {
            active.Clear[removed]();
        }

        ar.Gap();
        using (ar.Card("Jobs", emphasis: true))
        {
            ar.Caption("Click the tiles; each role has all and none. The icons come from the game through Dalamud.");
            ImGui.Dummy(new Vector2(0f, ar.Px(6f)));
            ar.JobPicker("jobs", jobs);
        }

        ar.Gap();
        using (ar.Card("Chips"))
        {
            ar.Caption("Several at once, with icons and counts");
            ar.FilterChips("places", Places, places);
            ImGui.Dummy(new Vector2(0f, ar.Px(8f)));
            ar.Caption("Exactly one");
            ar.ChoiceChips("view", Views, ref view);
            ImGui.Dummy(new Vector2(0f, ar.Px(8f)));
            ar.Caption("Three-way: click once for only these, twice for not these, a third time for no matter");
            ar.TriStateChips("traits", Traits, traits);
        }

        ar.Gap();
        using (ar.Card("Multi-select"))
        {
            ar.MultiSelect("Bait", Baits, baits, "Any bait");
        }
    }

    private (List<string> Labels, List<Action> Clear) ActiveLabels()
    {
        var labels = new List<string>();
        var clear = new List<Action>();
        if (jobs.Count > 0)
        {
            labels.Add($"Jobs: {string.Join(", ", jobs.Select(j => Jobs.Find(j)?.Abbreviation ?? "?"))}");
            clear.Add(jobs.Clear);
        }

        for (var i = 0; i < Places.Length; i++)
        {
            var index = i;
            if (places[i])
            {
                labels.Add($"Place: {Places[i].Label}");
                clear.Add(() => places[index] = false);
            }
        }

        if (view != 0)
        {
            labels.Add($"View: {Views[view].Label}");
            clear.Add(() => view = 0);
        }

        for (var i = 0; i < Traits.Length; i++)
        {
            var index = i;
            if (traits[i] != FilterState.Any)
            {
                labels.Add($"{(traits[i] == FilterState.Include ? "Only" : "Not")} {Traits[i].Label.ToLowerInvariant()}");
                clear.Add(() => traits[index] = FilterState.Any);
            }
        }

        var baitCount = baits.Count(b => b);
        if (baitCount > 0)
        {
            labels.Add($"Bait: {baitCount}");
            clear.Add(() => Array.Clear(baits));
        }

        return (labels, clear);
    }

    private void ClearAll()
    {
        jobs.Clear();
        Array.Clear(places);
        Array.Fill(traits, FilterState.Any);
        Array.Clear(baits);
        view = 0;
    }
}
