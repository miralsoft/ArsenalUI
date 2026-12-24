using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI.Drawing;

/// <summary>
/// Every text the library measures or draws goes through here, never straight to ImGui. Dalamud's
/// bindings pass a span without a pointer (an empty <c>stackalloc</c>, <c>default</c>) to ImGui as
/// NULL, and ImGui then reads it with <c>strlen</c>: an access violation that ends the game
/// process, which no exception handler can catch. An empty text is passed as an empty string
/// instead, or not drawn at all.
/// </summary>
internal static class SafeText
{
    /// <summary>The size of <paramref name="text"/> in the current font; an empty text is measured as ImGui measures "".</summary>
    internal static Vector2 Size(ReadOnlySpan<char> text) => text.IsEmpty ? ImGui.CalcTextSize(string.Empty) : ImGui.CalcTextSize(text);

    /// <summary>The size of <paramref name="text"/> wrapped at <paramref name="wrapWidth"/>.</summary>
    internal static Vector2 Size(ReadOnlySpan<char> text, bool hideTextAfterDoubleHash, float wrapWidth) =>
        text.IsEmpty ? ImGui.CalcTextSize(string.Empty) : ImGui.CalcTextSize(text, hideTextAfterDoubleHash, wrapWidth);

    /// <summary>Draws <paramref name="text"/>; nothing for an empty text.</summary>
    internal static void Draw(ImDrawListPtr drawList, Vector2 pos, uint color, ReadOnlySpan<char> text)
    {
        if (!text.IsEmpty)
        {
            drawList.AddText(pos, color, text);
        }
    }

    /// <summary>Draws <paramref name="text"/> in a font and size; nothing for an empty text.</summary>
    internal static void Draw(ImDrawListPtr drawList, ImFontPtr font, float size, Vector2 pos, uint color, ReadOnlySpan<char> text)
    {
        if (!text.IsEmpty)
        {
            drawList.AddText(font, size, pos, color, text);
        }
    }

    /// <summary>Draws <paramref name="text"/> in a font and size, wrapped; nothing for an empty text.</summary>
    internal static void Draw(ImDrawListPtr drawList, ImFontPtr font, float size, Vector2 pos, uint color, ReadOnlySpan<char> text, float wrapWidth)
    {
        if (!text.IsEmpty)
        {
            drawList.AddText(font, size, pos, color, text, wrapWidth);
        }
    }

    /// <summary>A line of text in a colour; an empty text still takes its line.</summary>
    internal static void Colored(Vector4 color, ReadOnlySpan<char> text)
    {
        if (text.IsEmpty)
        {
            ImGui.TextColored(color, string.Empty);
        }
        else
        {
            ImGui.TextColored(color, text);
        }
    }

    /// <summary>A line of text as an item; an empty text still takes its line, as ImGui's "" does.</summary>
    internal static void Unformatted(ReadOnlySpan<char> text)
    {
        if (text.IsEmpty)
        {
            ImGui.TextUnformatted(string.Empty);
        }
        else
        {
            ImGui.TextUnformatted(text);
        }
    }
}
