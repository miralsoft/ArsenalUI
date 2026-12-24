using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    // A short item, a label or a small icon lower than a control, that begins a line cannot know
    // what follows on it. So the tallest item that followed it last frame is remembered, and the
    // short item takes that height and stands on its centre. A line of nothing but labels has no
    // taller item and stays as tight as it was. Kept by the item's place in its id scope, and only
    // for lines that hold something taller.
    private readonly Dictionary<uint, float> tallerOnLine = [];
    private readonly Dictionary<uint, (int Frame, int Count)> shortInScope = [];

    private uint shortKey;
    private uint shortWindow;
    private Vector2 shortMin;
    private Vector2 shortMax;
    private float shortHeight;
    private float shortTallest;
    private bool shortOpen;
    private bool shortContinues;

    /// <summary>
    /// Claims an inline item lower than a control: after an item on the same line on that item's
    /// centre, and first on a line on the centre of the tallest item that follows it. Alone on its
    /// line, or among others of its kind, it takes only its own height. Returns where the content starts.
    /// </summary>
    internal Vector2 ShortBox(Vector2 content)
    {
        NoteShortLine();
        if (ImGuiP.GetCurrentWindow().DC.IsSameLine != 0)
        {
            CentreOnLine(content.Y);
            var at = ImGui.GetCursorScreenPos();
            ImGui.Dummy(content);
            return at;
        }

        CloseShortLine();
        var scope = ImGui.GetID("##short");
        var frame = ImGui.GetFrameCount();
        var seen = shortInScope.GetValueOrDefault(scope);
        var count = seen.Frame == frame ? seen.Count : 0;
        shortInScope[scope] = (frame, count + 1);
        shortKey = (uint)HashCode.Combine(scope, count);
        var height = MathF.Max(content.Y, tallerOnLine.GetValueOrDefault(shortKey));
        var min = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(content.X, height));
        shortWindow = WindowId();
        shortMin = min;
        shortMax = min + new Vector2(content.X, height);
        shortHeight = content.Y;
        shortTallest = 0f;
        shortOpen = true;
        shortContinues = false;
        return min + new Vector2(0f, MathF.Round((height - content.Y) * 0.5f));
    }

    /// <summary>
    /// Looks whether the line a short item began goes on, and how tall what followed was. Called at
    /// the start of every component, which is where the cursor still tells the line apart.
    /// </summary>
    private void NoteShortLine()
    {
        if (!shortOpen || WindowId() != shortWindow)
        {
            return;
        }

        var itemMin = ImGui.GetItemRectMin();
        if (shortContinues && itemMin.X >= shortMax.X - 0.5f && itemMin.Y < shortMax.Y)
        {
            shortTallest = MathF.Max(shortTallest, ImGui.GetItemRectMax().Y - itemMin.Y);
            shortContinues = false;
        }

        shortContinues |= ImGuiP.GetCurrentWindow().DC.IsSameLine != 0
            && MathF.Abs(ImGui.GetCursorScreenPos().Y - shortMin.Y) < 1f
            && ImGui.GetCursorScreenPos().X >= shortMax.X - 0.5f;
    }

    /// <summary>Ends the line a short item began and keeps what it needs next frame.</summary>
    private void CloseShortLine()
    {
        NoteShortLine();
        if (shortOpen && shortTallest > shortHeight + 0.5f)
        {
            tallerOnLine[shortKey] = shortTallest;
        }
        else if (shortOpen)
        {
            tallerOnLine.Remove(shortKey);
        }

        shortOpen = false;
        shortContinues = false;
    }
}
