using Dalamud.Bindings.ImGui;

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
            ar.Caption("The first step has its tokens but not the currency: no tick until every count is covered. Each count reads \"2 of 4\" in the interface language.");
        }
    }

    private static readonly GearPiece?[] Worn =
    [
        new(27023, "Augmented Credendum Greatsword of the Ascension", 730), null, new(27004, "Head", 730), new(27002, "Body", 720),
    ];

    private static readonly GearPiece?[] Aimed =
    [
        new(27023, "Augmented Credendum Greatsword of the Ascension", 730), null, new(27005, "Better head", 740), new(27002, "Body", 720),
    ];

    private static readonly MitPhase[] RelativePhases = [new(0f, "P1 Adds") { Length = 70f }, new(0f, "P2 Twins")];

    private static readonly MitMechanic[] RelativeMechanics =
    [
        new(12f, "Raidwide", Heavy: true) { Phase = 0 }, new(40f, "Buster", Heavy: true) { Kind = MechanicKind.TankBuster, Phase = 0 },
        new(8f, "Raidwide", Heavy: true) { Phase = 1 }, new(30f, "Stack") { Kind = MechanicKind.Stack, Phase = 1 },
    ];

    private static readonly MitLane[] RelativeLanes =
    [
        new("Tank", 62119, [new MitAction(38f, 2780, "Rampart", 20f, 90f) { Phase = 0 }, new MitAction(28f, 2780, "Rampart", 20f, 90f) { Phase = 1 }]),
        new("Healer", 62124, [new MitAction(10f, 16536, "Temperance", 20f, 120f) { Phase = 0 }, new MitAction(6f, 16536, "Temperance", 20f, 120f) { Phase = 1 }]),
    ];

    private bool clickableCompare;

    private void Components(ArFrame ar)
    {
        ar.Gap();
        using (ar.Card("Components"))
        {
            ar.Switch("Rows react to a click", ref clickableCompare);
            ar.GearCompare("##compare13", Worn, Aimed, new GearCompareOptions
            {
                OnClick = clickableCompare ? slot => window.ShowToast("Slot " + slot.ToString() + ".", ToastKind.Info) : null,
            });
            ar.Caption("Quiet rows unless a click does something; no off-hand row for a two-handed job; a shortened name in full on hover.");
            ar.Space(Spacing.Section);
            ar.MitigationTimeline("##phases13", RelativeMechanics, RelativeLanes, 0f, new MitTimelineOptions { Phases = RelativePhases, PhaseTimes = true, PixelsPerSecond = 6f });
            ar.Caption("Times counted from each phase's start, as the server sends them: both phases on one timeline, the boundary plain to see.");
            ar.MitigationTimeline("##phases13v", RelativeMechanics, RelativeLanes, 0f, new MitTimelineOptions { Phases = RelativePhases, PhaseTimes = true, Vertical = true, Height = 260f });
            ar.Space(Spacing.Section);
            ar.Button("Hover for a companion window", ButtonKind.Tonal);
            if (ImGui.IsItemHovered())
            {
                var at = ImGui.GetItemRectMin();
                if (ar.BeginCompanion("bis13", at - new System.Numerics.Vector2(0f, ar.Px(8f)), new System.Numerics.Vector2(0f, 1f), 300f, "Best in slot", outerWidth: true))
                {
                    ar.StateLine(BadgeState.Owned, "Owned, in the armoury chest");
                    ar.StateLine(BadgeState.Miss, "Ring: Augmented Credendum");
                    ar.EndCompanion();
                }
            }

            ar.Caption("A window the plugin places itself, every frame, beside the game's own interface, in the frame of tooltips and popovers.");
        }
    }
}
