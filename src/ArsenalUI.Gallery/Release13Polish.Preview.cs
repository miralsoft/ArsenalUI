using Dalamud.Bindings.ImGui;

namespace ArsenalUI.Gallery;

/// <summary>What Eorzea Arsenal found testing 1.3.0-preview.1 (items 35 to 43).</summary>
internal sealed partial class Release13Polish
{
    private static readonly string[] Months = ["Januar", "Februar", "September", "Dezember"];
    private static readonly string[] Drops = ["M9S", "Blitzimprägnierte Glasur", "Ring coffer"];

    private static readonly TableColumn[] Bosses =
    [
        new("Boss") { Fit = true, Sortable = false },
        new("Drop", 2f) { Sortable = false },
        new("Week") { Width = 70f, Sortable = false, AlignRight = true },
    ];

    private static readonly LegendEntry[] LegendFromStates =
    [
        LegendEntry.FromState(BadgeState.Ok, "On BiS", StateMarkStyle.Disc),
        LegendEntry.FromState(BadgeState.Partly, "Partly", StateMarkStyle.Disc),
        LegendEntry.FromState(BadgeState.Miss, "Wrong", StateMarkStyle.Disc),
        LegendEntry.FromState(BadgeState.Owned, "Owned"),
        LegendEntry.FromStage(StageState.Ticked, "Ticked stage"),
        LegendEntry.FromIcon(Dalamud.Interface.FontAwesomeIcon.Star, "Favourite", 0xFF4FC3F7u),
        LegendEntry.FromGameIcon(27023, "Lure"),
        LegendEntry.FromDrawing(static (list, min, size, color) => list.AddTriangleFilled(min + new System.Numerics.Vector2(size * 0.5f, size * 0.1f), min + new System.Numerics.Vector2(size * 0.9f, size * 0.9f), min + new System.Numerics.Vector2(size * 0.1f, size * 0.9f), color), "Own symbol"),
    ];

    private int monthA;
    private int monthB = 2;
    private int drop = 1;
    private int bossSort;
    private bool bossAscending = true;

    private void Preview(ArFrame ar)
    {
        ar.Gap();
        using (ar.Card("From testing preview 1"))
        {
            ar.Caption("Words break at spaces and after hyphens; a word that still does not fit is cut, in full on hover; no line ends in a separator.");
            var room = ar.Px(150f);
            var indent = MathF.Max(0f, ImGui.GetContentRegionAvail().X - room);
            ImGui.Indent(indent);
            ar.StateLine(BadgeState.Miss, "Großmeister-Kopfstück");
            ar.StateLine(BadgeState.Owned, "Königreichsmessing-Beinschienen");
            ar.Paragraph("Handgelenke · i785 · Waffe · i790");
            ar.Paragraph("Überschwänglichkeitsprüfung");
            ImGui.Unindent(indent);

            ar.Space(Spacing.Section);
            using (ar.Flow())
            {
                using (ar.FlowBlock("##from-month"))
                {
                    ar.Combo("##month-a", ref monthA, Months);
                }

                using (ar.FlowBlock("##until-month"))
                {
                    ar.Combo("##month-b", ref monthB, Months);
                }

                using (ar.FlowBlock("Drop"))
                {
                    ar.Combo("##drop13", ref drop, Drops);
                }
            }

            ar.Caption("Two blocks without a label keep their own widths and draw no caption line; a combo without a width is as wide as its widest entry.");

            ar.Space(Spacing.Section);
            using (var table = ar.Table("bosses13", Bosses, ref bossSort, ref bossAscending))
            {
                for (var i = 0; i < Drops.Length; i++)
                {
                    table.Row();
                    table.Cell(i == 0 ? "M9S" : i == 1 ? "M10S" : "M12S");
                    table.Cell(Drops[i]);
                    table.Cell((i + 2).ToString(System.Globalization.CultureInfo.InvariantCulture));
                }
            }

            ar.Caption("The boss column as wide as its widest cell, the week column fixed, the drop column taking the rest.");

            ar.Space(Spacing.Section);
            ar.GameIcon(27023, 48f);
            ImGui.SameLine();
            using (ar.Beside())
            {
                ar.StateLine(BadgeState.Owned, "Owned, in the armoury chest");
                ar.StateLine(BadgeState.Miss, "Ring: Augmented Credendum");
            }

            ar.Caption("Several lines beside a taller icon, centred on it as one block.");

            ar.Space(Spacing.Section);
            ar.Legend(LegendFromStates);
            ar.Caption("Legend entries from the states themselves, drawn by the same code as the lines and gear marks, and any other symbol.");
        }
    }
}
