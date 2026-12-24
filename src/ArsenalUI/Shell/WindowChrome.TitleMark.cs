using System.Numerics;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    /// <summary>The size of the mark before a title: the diamond, or larger where the window has its own icon.</summary>
    /// <summary>The title as the bar shows it: empty when the window shows its mark only.</summary>
    private static string ShownTitle(ArsenalWindow window) => window.ShowTitleText ? window.Title : string.Empty;

    private float TitleMarkSize(ArsenalWindow window, float diamond) => TitleIcon(window) is null ? diamond : diamond * 1.9f;

    /// <summary>The mark before a title: the window's or the host's icon, else the filled diamond in the house colour.</summary>
    private void TitleMark(ArsenalWindow window, ImDrawListPtr drawList, Vector2 min, float size, float line)
    {
        if (TitleIcon(window) is { } icon)
        {
            drawList.AddImage(icon, min, min + new Vector2(size));
            return;
        }

        Glyphs.Diamond(drawList, min, size, Style.House.Fill, filled: true, line);
    }

    /// <summary>
    /// The icon's handle for this frame, asked for every frame so Dalamud keeps the texture; null
    /// while it loads, when it failed, or when neither the window nor the host has one.
    /// </summary>
    private ImTextureID? TitleIcon(ArsenalWindow window)
    {
        var source = window.TitleIcon ?? host.WindowIcon;
        return source is not null && source.TryGetWrap(out var wrap, out _) && wrap is not null ? wrap.Handle : null;
    }

    /// <summary>Whether a window's title is set in capitals: where the theme asks, unless the window keeps its case.</summary>
    private bool TitleUpper(ArsenalWindow window) => Style.DisplayUpper && !window.KeepTitleCase;
}
