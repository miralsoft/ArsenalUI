using System.Numerics;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    private const ImGuiWindowFlags CompanionFlags =
        ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoSavedSettings
        | ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoDocking;

    // The names of the companion windows by id, made once; the card floor to restore at the end.
    private readonly Dictionary<string, string> companionNames = new(StringComparer.Ordinal);
    private readonly Dictionary<string, float> companionHeights = new(StringComparer.Ordinal);
    private int companionFloor;

    /// <summary>
    /// A small window the plugin places itself, every frame, beside the game's own interface, for
    /// example above the game's item tooltip: in the frame of ArsenalUI's tooltips and popovers
    /// (shadow, the theme's shape, the traced corners) with an optional title, sized to what is
    /// drawn in it: the width given, the height of its content. Not for a window the player drags: that is an <c>ArsenalOverlay</c>. Close with
    /// <see cref="EndCompanion"/> only when this returned true.
    /// </summary>
    /// <param name="id">An identifier unique within the plugin.</param>
    /// <param name="position">Where it stands on the screen, for example the corner of the game's tooltip.</param>
    /// <param name="pivot">Which point of the window <paramref name="position"/> is: (0, 0) its top left, (0, 1) its bottom left, so it grows upwards.</param>
    /// <param name="width">The width of its content, where text wraps, in unscaled pixels; the whole window's with <paramref name="outerWidth"/>.</param>
    /// <param name="title">A title above the content, or null.</param>
    /// <param name="interactive">Whether it takes the pointer; off by default, so the game's tooltip under the pointer stays.</param>
    /// <param name="outerWidth">Whether <paramref name="width"/> is the whole window's, frame and padding included, to match another frame such as the game's tooltip.</param>
    /// <returns>True when its content is to be drawn.</returns>
    public bool BeginCompanion(string id, Vector2 position, Vector2 pivot, float width = 320f, string? title = null, bool interactive = false, bool outerWidth = false)
    {
        ArgumentNullException.ThrowIfNull(id);
        ThrowIfClosed();
        if (!companionNames.TryGetValue(id, out var name))
        {
            // All plugins share one ImGui context: the plugin's own name keeps two from sharing a window.
            name = $"##companion.{host.PluginId}.{id}";
            companionNames[id] = name;
        }

        // A fixed width and a height that fits: an auto-sized width would follow its own wrapped
        // text, which wraps at the window's width, and stay as narrow as it first appeared.
        var padding = new Vector2(Px(Style.SpaceUnit * 3.5f), Px(Style.SpaceUnit * 2.5f));
        var windowWidth = outerWidth ? Px(width) : Px(width) + (padding.X * 2f);
        ImGui.SetNextWindowSize(new Vector2(windowWidth, 0f), ImGuiCond.Always);

        // The whole window kept on the screen, whatever the plugin computes from the game's
        // interface: placed by its pivot at the size it had last frame.
        var screen = ImGui.GetMainViewport();
        var size = new Vector2(windowWidth, companionHeights.GetValueOrDefault(name));
        var topLeft = position - (pivot * size);
        var limit = Vector2.Max(screen.WorkPos, screen.WorkPos + screen.WorkSize - size);
        ImGui.SetNextWindowPos(Vector2.Clamp(topLeft, screen.WorkPos, limit), ImGuiCond.Always);
        ImGui.PushStyleColor(ImGuiCol.WindowBg, 0u);
        ImGui.PushStyleColor(ImGuiCol.Border, 0u);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, padding);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0f);
        var flags = interactive ? CompanionFlags : CompanionFlags | ImGuiWindowFlags.NoInputs;
        if (!ImGui.Begin(name, flags))
        {
            ImGui.End();
            ImGui.PopStyleVar(2);
            ImGui.PopStyleColor(2);
            return false;
        }

        // In front of every window each frame: it does not take focus when it appears, so once the
        // player clicks a window under it, that window would otherwise stay in front and hide it.
        ImGuiP.BringWindowToDisplayFront(ImGuiP.GetCurrentWindow());
        ScaleText();
        var pos = ImGui.GetWindowPos();
        companionHeights[name] = ImGui.GetWindowSize().Y;
        FloatingFrame(ImGui.GetWindowDrawList(), pos, pos + ImGui.GetWindowSize());
        companionFloor = cardFloor;
        cardFloor = cardDepth;
        ImGui.PushTextWrapPos(0f);
        ImGui.PushItemWidth(windowWidth - (padding.X * 2f));
        if (title is not null)
        {
            using (Font(FontRole.Heading))
            {
                Styled(Label.Visible(title), Style.Title, Style.DisplayUpper);
            }

            var at = ImGui.GetCursorScreenPos();
            var right = MathF.Max(at.X + Px(40f), pos.X + ImGui.GetWindowSize().X - Px(Style.SpaceUnit * 3.5f));
            ImGui.GetWindowDrawList().AddLine(at, new Vector2(right, at.Y), Style.Rule, Px(Style.LineWidth));
            ImGui.Dummy(new Vector2(0f, Px(Style.SpaceUnit * 2f)));
        }

        return true;
    }

    /// <summary>Closes a window opened by <see cref="BeginCompanion"/>.</summary>
    public void EndCompanion()
    {
        ThrowIfClosed();
        ImGui.PopItemWidth();
        ImGui.PopTextWrapPos();
        cardFloor = companionFloor;
        ImGui.End();
        ImGui.PopStyleVar(2);
        ImGui.PopStyleColor(2);
    }
}
