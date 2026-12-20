namespace ArsenalUI.Gallery;

/// <summary>Group E: states and legends; group F: components.</summary>
internal sealed partial class Release13Polish
{
    private static readonly LegendEntry[] StateLegend =
    [
        new(LegendSymbol.Check, "Equipped"), new(LegendSymbol.Owned, "Owned, not equipped"), new(LegendSymbol.Best, "Already the best"),
        new(LegendSymbol.Cross, "Missing"),
    ];

    private static readonly LegendEntry[] StageLegend =
    [
        new(LegendSymbol.StageHeld, "Held"), new(LegendSymbol.StageTicked, "Done"), new(LegendSymbol.StageMissing, "Missing"),
    ];

    private static readonly SourceStep[] TwoCounts =
    [
        new("Buy the token from the vendor", 65002) { Have = 2, Need = 2, Counts = [new SourceCount(300, 500, 65049)] },
        new("Exchange the token", 65002) { Have = 1, Need = 1, Counts = [new SourceCount(1, 1)] },
    ];

    private static readonly GearPiece?[] Gear =
    [
        new(27023, "Main hand", 730), null, new(27004, "Head", 730), new(27002, "Body", 720), new(27005, "Hands", 730),
    ];

    private static BadgeState? GearState(GearSlot slot) => slot switch
    {
        GearSlot.MainHand => BadgeState.Ok,
        GearSlot.Head => BadgeState.Owned,
        GearSlot.Body => BadgeState.Best,
        GearSlot.Hands => BadgeState.Miss,
        _ => null,
    };

    private static void States(ArFrame ar)
    {
        ar.Gap();
        using (ar.Card("States and legends"))
        {
            ar.StateLine(BadgeState.Owned, "Owned, not equipped");
            ar.StateLine(BadgeState.Best, "Already the best possible");
            ar.Badge("Owned", BadgeState.Owned);
            Dalamud.Bindings.ImGui.ImGui.SameLine();
            ar.Badge("Best", BadgeState.Best);
            ar.Legend(StateLegend);
            ar.GearSlots("##gear13", Gear, new GearSlotsOptions { States = GearState });
            ar.Space(Spacing.Section);
            ar.StageTrack("##stage-legend13", Stages);
            ar.Legend(StageLegend);
            ar.Caption("A legend for a stage track shows the track's own marks.");
            ar.Space(Spacing.Section);
            ar.SourcingSteps(TwoCounts);
            ar.Caption("The first step has its tokens but not the currency: no tick until every count is covered.");
        }
    }

    private static void Components(ArFrame ar)
    {
    }
}
