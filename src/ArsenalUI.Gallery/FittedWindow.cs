namespace ArsenalUI.Gallery;

/// <summary>A small window whose height follows its content, like Fate Compass's compact view.</summary>
internal sealed class FittedWindow : ArsenalWindow
{
    private int rows = 3;

    public FittedWindow(ArsenalUi ui)
        : base(ui, "Fitted window", "fitted")
    {
        FitHeightToContent = true;
        Size = new System.Numerics.Vector2(320f, 200f);
        SizeCondition = Dalamud.Bindings.ImGui.ImGuiCond.FirstUseEver;
    }

    protected override void DrawContent(ArFrame ar)
    {
        for (var i = 0; i < rows; i++)
        {
            ar.Paragraph($"Row {i + 1}");
        }

        if (ar.Button("Add a row", ButtonKind.Tonal))
        {
            rows++;
        }

        Dalamud.Bindings.ImGui.ImGui.SameLine();
        if (ar.Button("Remove one", ButtonKind.Text) && rows > 1)
        {
            rows--;
        }

        ar.Caption("Change the width; the height follows the rows.");
    }
}
