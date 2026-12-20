namespace ArsenalUI.Gallery;

/// <summary>A small window that fits its content, within a minimum height and a share of the screen, like a small dialog.</summary>
internal sealed class FittedWindow : ArsenalWindow
{
    private int rows = 3;

    public FittedWindow(ArsenalUi ui)
        : base(ui, "Fitted window", "fitted")
    {
        FitToContent = new ContentFit { MinHeight = 120f, MaxScreenShare = 0.6f };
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

        ar.Caption("Change the width; the height follows the rows, up to 60 % of the screen, then it scrolls.");
    }
}
