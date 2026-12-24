using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace ArsenalUI.Gallery;

/// <summary>What Eorzea Arsenal found on preview 16 while its help pictures were taken (items 69 to 81).</summary>
internal sealed partial class Release13Polish
{
    private static readonly uint[] LineJobs = [19, 21, 24, 33];
    private static readonly string[] Views = ["List", "Shopping list", "Grid with icons"];
    private static readonly string[] Shown = ["Everything there is to show", "Incomplete slots only", "With materia"];
    private static readonly PickerItem[] Reasons = [new("Weekly token"), new("Crafted")];

    private static readonly TableColumn[] Absences =
    [
        new("Who") { Sortable = false },
        new("When") { Fit = true, Sortable = false },
        new(string.Empty) { Fit = true, Sortable = false },
    ];

    private static readonly MitMechanic[] Hits = [new(0f, "First hit", true), new(20f, "Stack"), new(60f, "Last")];

    private static readonly MitLane[] Lanes =
    [
        new("PLD", 19, [new(0f, 405u, "Sentinel", 15f, 30f), new(30f, 406u, "Rampart", 20f, 40f), new(60f, 407u, "Veil", 10f, 20f)]),
    ];

    private readonly bool[] teams = [true, false, true];
    private string subject = "The list stays empty";
    private string happened = "I opened the page and saw nothing.";
    private int reason;
    private int listView;
    private int listShown;
    private int absenceSort;
    private bool absenceAscending = true;
    private float fieldScale = 1f;
    private float rangeFrom = 1.5f;
    private float rangeTo = 2.25f;
    private bool syncOn = true;

    private void HelpPictures(ArFrame ar)
    {
        ar.Gap();
        using (ar.Card("From the help pictures"))
        {
            CentredLabels(ar);
            FieldsAndFlow(ar);
            RoomForContent(ar);
            TimelineEnds(ar);
        }
    }

    private static void BestTime(ArFrame ar) => ar.Badge("Best time", BadgeState.Ok, compact: true);

    private static void CentredLabels(ArFrame ar)
    {
        ar.Spinner();
        ImGui.SameLine();
        ar.RowText("Waiting for confirmation");

        ar.ItemLabel(27023, "Little Wobbler", 3);
        ImGui.SameLine();
        BestTime(ar);
        ImGui.SameLine(0f, ar.Px(32f));
        BestTime(ar);
        ImGui.SameLine();
        ar.ItemLabel(27023, "Little Wobbler", 3);

        ar.IconLabel("Tank", FontAwesomeIcon.ShieldAlt);
        ImGui.SameLine();
        ar.RowText("3 in the core");
        ImGui.SameLine(0f, ar.Px(32f));
        ar.Caption("Jobs:");
        ImGui.SameLine();
        ar.JobIcons(LineJobs);
        ImGui.SameLine();
        ar.Button("Plan", ButtonKind.Tonal);

        ar.GameIcon(27004, 24f);
        ImGui.SameLine();
        BestTime(ar);
        ImGui.SameLine(0f, ar.Px(32f));
        ar.RowText("Next stage:");
        ImGui.SameLine();
        ar.Link("Phantom sword");
        ar.Caption("Spinner, item and icon labels, job icons, game icons and captions share the centre line with what stands beside them, in either order.");

        ar.ItemLabel(27002, "First of a list");
        ar.ItemLabel(27004, "Second of a list");
        ar.ItemLabel(27005, "Third of a list");
        ar.Caption("A list of nothing but labels stays as tight as it was.");

        ar.Heading("My layout");
        ImGui.SameLine();
        ar.Badge("unsaved changes", BadgeState.Wait, compact: true);
        ar.Caption("A badge after a heading stands on the heading's centre line.");

        if (ImGui.BeginTable("##advisor69", 4, ImGuiTableFlags.SizingFixedFit))
        {
            ImGui.TableSetupColumn("##worn");
            ImGui.TableSetupColumn("##arrow");
            ImGui.TableSetupColumn("##aimed");
            ImGui.TableSetupColumn("##state", ImGuiTableColumnFlags.WidthStretch);
            ImGui.TableNextColumn();
            ar.GameIcon(27023, 46f);
            ImGui.TableNextColumn();
            ar.Symbol(FontAwesomeIcon.ArrowRight);
            ImGui.TableNextColumn();
            ar.GameIcon(27004, 46f);
            ImGui.TableNextColumn();
            ar.StateLine(BadgeState.Ok, "Body, i790");
            ImGui.EndTable();
        }

        ar.Caption("In a plain ImGui table, an arrow and a state line stand on the centre of the icon in the cell before.");
        ar.Space(Spacing.Section);
    }

    private void FieldsAndFlow(ArFrame ar)
    {
        ar.TextField("Subject", ref subject);
        ar.TextArea("What happened?", ref happened);
        ar.Picker("Source", ref reason, Reasons);
        ar.Slider("Scale", ref fieldScale, 0f, 2f);
        ar.RangeSlider("Range", ref rangeFrom, ref rangeTo, 0f, 9f, "0.00");
        ar.Caption("A label stands close to its own field; numbers follow the interface language, not the system's.");
        ar.Space(Spacing.Section);

        using (ar.Flow())
        {
            using (ar.FlowBlock("View"))
            {
                ar.SegmentedControl("##view69", ref listView, Views);
            }

            using (ar.FlowBlock("Show"))
            {
                ar.Combo("##show69", ref listShown, Shown);
            }
        }

        ar.Caption("Make the window narrower and wider again: at the same width the two blocks always stand the same way.");
        ar.Space(Spacing.Section);
    }

    private void RoomForContent(ArFrame ar)
    {
        ar.Button("Share", ButtonKind.Tonal);
        if (ar.BeginPopover("##share69"))
        {
            ar.Caption("Share the goal with these teams:");
            ar.Checkbox("Team Alpha", ref teams[0]);
            ar.Checkbox("Team Beta", ref teams[1]);
            ar.Checkbox("Team Gamma", ref teams[2]);
            ar.EndPopover();
        }

        ar.Caption("A popover is as high as its content and scrolls only where the screen is too short.");

        using (var table = ar.Table("absences69", Absences, ref absenceSort, ref absenceAscending))
        {
            for (var i = 0; i < 2; i++)
            {
                table.Row();
                using (table.CellContent())
                {
                    ar.RowText(i == 0 ? "Rotti Puppe" : "Mira Sol");
                    if (ar.BeginRichTooltip(320f))
                    {
                        ar.Paragraph("A tooltip opened from a cell has its own width, and its text wraps there from the first frame on.");
                        ar.StateLine(BadgeState.Ok, "The cell's width is in force again after it.");
                        ar.EndRichTooltip();
                    }
                }

                table.Cell("24.12.2026 - 31.12.2026");
                using (table.CellContent())
                {
                    ar.Button("Edit", FontAwesomeIcon.Pen, ButtonKind.Tonal);
                    ImGui.SameLine();
                    ar.Button("Delete", FontAwesomeIcon.Trash, ButtonKind.Danger);
                }
            }
        }

        ar.Caption("Hover a name. The buttons show their labels wherever the table has room, and only their icons where it does not.");

        using (ar.SettingRow("Sync the collection"))
        {
            ar.Switch("##sync69", ref syncOn);
            ar.SettingAction("Sync again", enabled: !syncOn);
        }

        ImGui.BeginDisabled();
        ar.Button("Fill##off69");
        ImGui.SameLine();
        ar.Chip("Chip##off69", ref syncOn);
        ImGui.SameLine();
        ar.Switch("Switch##off69", ref syncOn);
        ImGui.EndDisabled();
        ar.Caption("The action is off while the switch is on; below it, controls inside ImGui's BeginDisabled look as disabled as they are.");
        ar.Space(Spacing.Section);
    }

    private static void TimelineEnds(ArFrame ar)
    {
        ar.MitigationTimeline("##ends69", Hits, Lanes, 60f);
        ar.MitigationTimeline("##ends69-vertical", Hits, Lanes, 60f, new MitTimelineOptions { Vertical = true, PixelsPerSecond = 5f, Height = 360f });
        ar.Caption("Actions at the very start and the very end are whole; in the vertical one the bars stand right beside their icon.");
    }
}
