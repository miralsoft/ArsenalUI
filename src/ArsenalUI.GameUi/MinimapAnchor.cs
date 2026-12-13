using System.Numerics;
using Dalamud.Plugin.Services;

namespace ArsenalUI.GameUi;

/// <summary>
/// Attaches the launcher icon to the game's minimap: the icon sits beside its bottom-left corner
/// and follows it when the player moves the minimap. Reads the game's <c>_NaviMap</c> addon
/// through Dalamud's wrapper, nothing else.
/// </summary>
/// <remarks>
/// Crash safety (Dalamud profile): every read is checked, and the first failure switches the
/// anchor off for the session and says why in <see cref="Problem"/>. The icon then stays where it
/// was placed freely, so the player loses the attachment, never the icon.
/// </remarks>
public sealed class MinimapAnchor : ILauncherAnchor
{
    private readonly IGameGui gameGui;
    private readonly IPluginLog? log;

    /// <summary>Creates the anchor.</summary>
    /// <param name="gameGui">Dalamud's game interface service, as injected into the plugin.</param>
    /// <param name="log">Where to report a failure, or null.</param>
    public MinimapAnchor(IGameGui gameGui, IPluginLog? log = null)
    {
        ArgumentNullException.ThrowIfNull(gameGui);
        this.gameGui = gameGui;
        this.log = log;
    }

    /// <summary>Whether the anchor switched itself off after a failure.</summary>
    public bool Failed { get; private set; }

    /// <summary>Why it switched itself off, or null.</summary>
    public string? Problem { get; private set; }

    /// <summary>Whether the launcher hides while a game window the player opened lies over it.</summary>
    public bool HideWhenCovered { get; set; } = true;

    /// <summary>The size the launcher takes, in unscaled pixels, for the covering test.</summary>
    public float CoverSize { get; set; } = 40f;

    /// <inheritdoc />
    public bool Hidden
    {
        get
        {
            if (!HideWhenCovered || lastPosition is not { } position)
            {
                return false;
            }

            // The launcher sits left of and above the anchor point.
            var size = new Vector2(CoverSize * Dalamud.Interface.Utility.ImGuiHelpers.GlobalScale);
            return GameWindows.IsCovered(position - size, position, "_NaviMap");
        }
    }

    /// <inheritdoc />
    /// <remarks>
    /// True once the game has created the minimap, which it does at login and removes at logout; a
    /// minimap the player hid still exists, so hiding it does not take the launcher away. After a
    /// failure this stays true, so the icon falls back to its free place rather than vanishing.
    /// </remarks>
    public bool InGame
    {
        get
        {
            if (Failed)
            {
                return true;
            }

            try
            {
                return !gameGui.GetAddonByName("_NaviMap"u8, 1).IsNull;
            }
#pragma warning disable CA1031 // Any failure reading the game's interface ends the feature for the session, by design.
            catch (Exception ex)
#pragma warning restore CA1031
            {
                Failed = true;
                Problem = ex.Message;
                log?.Warning(ex, "ArsenalUI.GameUi: the minimap anchor failed and is off for this session.");
                return true;
            }
        }
    }

    private Vector2? lastPosition;

    /// <inheritdoc />
    public Vector2? Position
    {
        get
        {
            if (Failed)
            {
                return null;
            }

            try
            {
                var addon = gameGui.GetAddonByName("_NaviMap"u8, 1);
                if (addon.IsNull || !addon.IsReady || !addon.IsVisible)
                {
                    return null;
                }

                var position = addon.Position + new Vector2(0f, addon.ScaledHeight);
                lastPosition = position;
                return position;
            }
#pragma warning disable CA1031 // Any failure reading the game's interface ends the feature for the session, by design.
            catch (Exception ex)
#pragma warning restore CA1031
            {
                Failed = true;
                Problem = ex.Message;
                log?.Warning(ex, "ArsenalUI.GameUi: the minimap anchor failed and is off for this session.");
                return null;
            }
        }
    }
}
