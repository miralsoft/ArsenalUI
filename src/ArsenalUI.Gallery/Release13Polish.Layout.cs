using ArsenalUI.Core.Text;
using Dalamud.Interface;

namespace ArsenalUI.Gallery;

/// <summary>Group D: layout.</summary>
internal sealed partial class Release13Polish
{
    private static readonly string[] Orders = ["Item level", "Name"];
    private static readonly string[] Sets = ["Main", "Alt", "Crafter"];
    private static readonly string[] Answers = ["Yes", "Maybe", "No"];

    private readonly LogBuffer log = MakeLog();
    private int order;
    private int set;
    private DateOnly? from = DateOnly.FromDateTime(DateTime.Today);
    private DateOnly? until;
    private string note = string.Empty;
    private DateOnly? day;
    private int? answer;

    private static LogBuffer MakeLog()
    {
        var buffer = new LogBuffer(50);
        buffer.Add(LogLevel.Info, "Inventory synced.");
        buffer.Add(LogLevel.Warning, "One retainer was not reached.");
        return buffer;
    }

    private static int Marks(DateOnly d) => d.Day % 5 == 0 ? 2 : d.Day % 3 == 0 ? 1 : 0;

    private void Layout(ArFrame ar)
    {
        ar.Gap();
        using (ar.Card("Layout"))
        {
            using (ar.Flow())
            {
                using (ar.FlowBlock("Reihenfolge der Gegenstände"))
                {
                    ar.SegmentedControl("##order13", ref order, Orders);
                }

                using (ar.FlowBlock("Gear set", 160f))
                {
                    ar.Combo("##set13", ref set, Sets);
                }
            }

            ar.Caption("Flow blocks as wide as their content: a label in any language does not wrap.");
            using (ar.Flow())
            {
                using (ar.FlowBlock("From"))
                {
                    ar.DateField("##from13", ref from, 160f);
                }

                using (ar.FlowBlock("Until"))
                {
                    ar.DateField("##until13", ref until, 160f);
                }

                using (ar.FlowBlock("Note", 220f))
                {
                    ar.TextField("##note13", ref note, 80, "Optional");
                }
            }

            ar.Caption("Two dates and a note side by side: a date field takes a width.");
            var fitted = plugin.Fitted.IsOpen;
            if (ar.Switch("A window that fits its content", ref fitted))
            {
                plugin.Fitted.IsOpen = fitted;
            }

            ar.Space(Spacing.Section);
            ar.Calendar("##calendar13", ref day, Marks, new CalendarOptions { DimPast = true });
            ar.Caption("The calendar on a panel of its own; with DimPast the days before today are muted, still clickable.");

            if (ar.Section("Finished jobs", defaultOpen: false, badge: "17"))
            {
                ar.Paragraph("A section and a tree node fold with the same chevron; counts stand right after the title.");
            }

            if (ar.TreeNode("Members", FontAwesomeIcon.Users, count: 8))
            {
                ar.Paragraph("Rotti Puppe, Mira Sol and six more.");
                ar.TreePop();
            }

            ar.ListItem(new ListEntry("To do") { Subtitle = "Three weekly tasks", Icon = FontAwesomeIcon.Tasks, Trailing = "1 of 3", Opens = true });
            ar.Caption("A larger chevron within reach of the text, stronger on hover.");
            ar.LogView("##log13", log, new LogViewOptions { AllowClear = true, Height = 120f });
            ar.Caption("\"Clear\" keeps its width and asks \"Sure?\" on the first click; the full hint is in its tooltip.");
            ar.SegmentedControl("##answer13", ref answer, Answers);
            ar.Caption(answer is null ? "No answer yet: choose one." : "Click the chosen answer again to take it back.");
        }
    }
}
