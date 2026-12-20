using System.Numerics;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    /// <summary>
    /// A section heading in the heading size with the tang, the short house-colour bar before it.
    /// Set in capitals where the theme asks for them.
    /// </summary>
    /// <param name="text">The heading.</param>
    public void Heading(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        ThrowIfClosed();
        // While the settings are searched, a heading stays as long as a row under it, up to the next
        // heading or the end of its card, matched last frame, so a result keeps its section's name.
        var tracked = SuppressedBySearch;
        if (tracked)
        {
            CloseSearchHeading();
            var key = headingOrdinal++;
            openHeading = key;
            openHeadingShownAt = settingsShown;
            openHeadingDepth = cardDepth;
            if (!headingMatches.TryGetValue(key, out var matched) || matched == 0)
            {
                return;
            }

            settingsBlockDepth++;
        }

        HeadingCore(text);
        if (tracked)
        {
            settingsBlockDepth--;
        }
    }

    private void HeadingCore(string text)
    {
        SpaceBeforeSection();
        using var font = Font(FontRole.Heading);
        var lineHeight = ImGui.GetTextLineHeight();
        var tang = new Vector2(Px(3f), lineHeight * 0.72f);
        var gap = Px(Style.SpaceUnit * 2.5f);
        var min = ImGui.GetCursorScreenPos();

        ImGui.GetWindowDrawList().AddRectFilled(
            min + new Vector2(0f, (lineHeight - tang.Y) * 0.5f),
            min + new Vector2(tang.X, (lineHeight + tang.Y) * 0.5f),
            Style.House.Fill);

        ImGui.SetCursorScreenPos(min + new Vector2(tang.X + gap, 0f));
        Styled(Label.Visible(text), Style.Title, Style.DisplayUpper);
    }
    // Headings outside setting rows while the settings are searched: by their order in the frame,
    // how many rows under each matched last frame; the heading whose rows are counted now.
    private readonly Dictionary<int, int> headingMatches = [];
    private int headingOrdinal;
    private int openHeading = -1;
    private int openHeadingShownAt;
    private int openHeadingDepth;

    /// <summary>Ends the counting of the open heading's rows, at the next heading, the end of a card or of the frame.</summary>
    private void CloseSearchHeading()
    {
        if (openHeading >= 0)
        {
            headingMatches[openHeading] = settingsShown - openHeadingShownAt;
            openHeading = -1;
        }
    }
}
