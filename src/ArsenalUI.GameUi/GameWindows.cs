using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace ArsenalUI.GameUi;

/// <summary>Where an overlay sits against a game window.</summary>
public enum AnchorSide
{
    /// <summary>To the right, top edges level; on the left when there is no room.</summary>
    Right,

    /// <summary>To the left, top edges level; on the right when there is no room.</summary>
    Left,

    /// <summary>Above, left edges level; below when there is no room.</summary>
    Above,

    /// <summary>Below, left edges level; above when there is no room.</summary>
    Below,
}

/// <summary>
/// Whether one of the game's windows the player opened lies over a spot. A Dalamud overlay always
/// draws above the game's interface, so a small overlay such as a minimap button should step aside
/// when, say, the map or a shop window is opened over it. The permanent HUD (hotbars, chat, party
/// list, minimap and so on) does not count.
/// </summary>
public static unsafe class GameWindows
{
    /// <summary>The HUD elements that are always on screen and never count as covering.</summary>
    public static IReadOnlySet<string> PermanentHud { get; } = new HashSet<string>(StringComparer.Ordinal)
    {
        "_NaviMap", "_NaviMapContainer",
        "_ActionBar", "_ActionBar01", "_ActionBar02", "_ActionBar03", "_ActionBar04",
        "_ActionBar05", "_ActionBar06", "_ActionBar07", "_ActionBar08", "_ActionBar09",
        "_ActionCross", "_ActionDoubleCrossL", "_ActionDoubleCrossR",
        "_ParameterWidget", "_Status", "_StatusCustom0", "_StatusCustom1", "_StatusCustom2",
        "_StatusCustom3", "_TargetInfo", "_TargetInfoMainTarget", "_TargetInfoCastBar",
        "_TargetInfoBuffDebuff", "_FocusTargetInfo", "_PartyList", "_LimitBreak",
        "_ScreenText", "_ScreenFrame", "_Notification", "_ChatLog", "_ChatLogPanel_0",
        "_ChatLogPanel_1", "_ChatLogPanel_2", "_ChatLogPanel_3", "_DTR", "_MainCommand",
        "_Money", "_Exp", "_BagWidget", "_Journal", "_ToDoList", "_NaviMapPassage",
        "_LocationTitle", "_LocationTitleShort", "_AreaText", "_WideText", "_ScreenInfo",
    };

    /// <summary>
    /// True when an open game window, other than the permanent HUD and <paramref name="ignore"/>,
    /// overlaps the rectangle from <paramref name="min"/> to <paramref name="max"/>. Any failure
    /// reading the game counts as not covered: a display decision never takes the game down.
    /// </summary>
    public static bool IsCovered(Vector2 min, Vector2 max, string? ignore = null)
    {
        try
        {
            var stage = AtkStage.Instance();
            if (stage is null || stage->RaptureAtkUnitManager is null)
            {
                return false;
            }

            var units = &stage->RaptureAtkUnitManager->AtkUnitManager.FocusedUnitsList;
            for (var i = 0; i < units->Count; i++)
            {
                var unit = units->Entries[i].Value;
                if (unit is null || !unit->IsVisible || unit->RootNode is null)
                {
                    continue;
                }

                var name = unit->NameString;
                if (string.IsNullOrEmpty(name) || PermanentHud.Contains(name) || string.Equals(name, ignore, StringComparison.Ordinal))
                {
                    continue;
                }

                var width = unit->RootNode->Width * unit->Scale;
                var height = unit->RootNode->Height * unit->Scale;
                if (width > 1f && height > 1f && unit->X < max.X && unit->X + width > min.X && unit->Y < max.Y && unit->Y + height > min.Y)
                {
                    return true;
                }
            }

            return false;
        }
#pragma warning disable CA1031 // Any failure reading the game's interface counts as not covered, by design.
        catch (Exception)
#pragma warning restore CA1031
        {
            return false;
        }
    }
}

/// <summary>
/// Places an <see cref="ArsenalOverlay"/> next to a game window, for example beside the item
/// tooltip (<c>ItemDetail</c>), and hides it while that window is closed. With
/// <see cref="HideWhenCovered"/> it also steps aside when another game window lies over its spot.
/// </summary>
public sealed class AddonAnchor : IOverlayPlacement
{
    private readonly IGameGui gameGui;
    private readonly string addonName;

    /// <summary>An anchor to the game window <paramref name="addonName"/> on <paramref name="side"/>.</summary>
    public AddonAnchor(IGameGui gameGui, string addonName, AnchorSide side = AnchorSide.Right)
    {
        ArgumentNullException.ThrowIfNull(gameGui);
        ArgumentNullException.ThrowIfNull(addonName);
        this.gameGui = gameGui;
        this.addonName = addonName;
        Side = side;
    }

    /// <summary>Which side it prefers.</summary>
    public AnchorSide Side { get; set; }

    /// <summary>The gap to the game window, in unscaled pixels.</summary>
    public float Gap { get; set; } = 6f;

    /// <summary>Whether it hides while another game window covers its spot.</summary>
    public bool HideWhenCovered { get; set; }

    /// <summary>Whether reading the game failed; it stays hidden for the session then.</summary>
    public bool Failed { get; private set; }

    /// <inheritdoc />
    public bool TryPlace(Vector2 size, out Vector2 position)
    {
        position = default;
        if (Failed)
        {
            return false;
        }

        try
        {
            var addon = gameGui.GetAddonByName(addonName, 1);
            if (addon.IsNull || !addon.IsReady || !addon.IsVisible)
            {
                return false;
            }

            var min = addon.Position;
            var max = min + new Vector2(addon.ScaledWidth, addon.ScaledHeight);
            var screen = ImGui.GetMainViewport().Size;
            var gap = Gap * Dalamud.Interface.Utility.ImGuiHelpers.GlobalScale;
            position = Side switch
            {
                AnchorSide.Right => max.X + gap + size.X <= screen.X ? new Vector2(max.X + gap, min.Y) : new Vector2(min.X - gap - size.X, min.Y),
                AnchorSide.Left => min.X - gap - size.X >= 0f ? new Vector2(min.X - gap - size.X, min.Y) : new Vector2(max.X + gap, min.Y),
                AnchorSide.Above => min.Y - gap - size.Y >= 0f ? new Vector2(min.X, min.Y - gap - size.Y) : new Vector2(min.X, max.Y + gap),
                _ => max.Y + gap + size.Y <= screen.Y ? new Vector2(min.X, max.Y + gap) : new Vector2(min.X, min.Y - gap - size.Y),
            };
            position = Vector2.Clamp(position, Vector2.Zero, Vector2.Max(Vector2.Zero, screen - size));
            return !HideWhenCovered || !GameWindows.IsCovered(position, position + size, addonName);
        }
#pragma warning disable CA1031 // Any failure reading the game's interface ends the anchor for the session, by design.
        catch (Exception)
#pragma warning restore CA1031
        {
            Failed = true;
            return false;
        }
    }
}
