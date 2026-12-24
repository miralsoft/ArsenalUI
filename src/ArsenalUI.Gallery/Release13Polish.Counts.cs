using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace ArsenalUI.Gallery;

/// <summary>Group C: counts and values.</summary>
internal sealed partial class Release13Polish
{
    private static void Counts(ArFrame ar)
    {
        ar.Gap();
        using (ar.Card("Counts and values"))
        {
            ar.RowText("A count as a value:");
            ImGui.SameLine();
            ar.Value(1, 3);
            ar.GroupGap();
            ar.Value(12500, 20000, ar.Style.AccentText);
            ar.ListItem("To do", "Weekly tasks", FontAwesomeIcon.Tasks, trailing: "1 of 3");
            ar.ProgressBar(0.4f, "2 of 5", "5 of 5");
            ar.KeyValue("Item level", "730");
            ar.KeyValue("Pieces", "11 of 12");
            ar.Ingredient(20006, "Earth Shard", 0, 20000);
            ar.GameIcon(60438, 40f);
            ImGui.SameLine();
            ar.Ingredient(20010, "Wind Crystal", 99, 60);
            ar.Caption("Numbers in the figure face, the words between them in the body face; ingredient counts in the same form, inside the card, and on the centre line beside a taller icon.");
        }
    }
}
