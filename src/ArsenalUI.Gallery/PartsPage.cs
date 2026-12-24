using System.Numerics;
using ArsenalUI.Core.Notes;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI.Gallery;

/// <summary>The plugin parts page: settings rows, the language choice, the launcher and What's new.</summary>
internal sealed class PartsPage
{
    private static readonly ReleaseNote[] Notes =
    [
        new("0.3.0", "13 December 2026", ["Windows fold into a small bar and unfold again, animated.", "Click-through, with a hand on the title bar to turn it off.", "Plugin parts: settings rows, language, launcher icon, server info bar entry."]),
        new("0.2.0", "13 December 2026", ["Own title bar, navigation rail, status bar and side column.", "Tables, filters, toasts and dialogs."]),
        new("0.1.0", "12 December 2026", ["First building blocks under the Schmiede and Ätherit themes."]),
    ];

    private readonly Plugin plugin;
    private bool sound = true;
    private int refresh = 30;

    public PartsPage(Plugin plugin) => this.plugin = plugin;

    public void Draw(ArFrame ar)
    {
        ar.Display("Plugin parts", "The pieces every plugin needs: settings rows, the language choice, the launcher icon and What's new.");
        using (ar.Card("Settings", emphasis: true))
        {
            var language = plugin.Configuration.Language;
            using (ar.SettingRow("Language", "Follows Dalamud unless you pick one. Changes the library's own words at once."))
            {
                if (ar.LanguageSetting("##language", ref language))
                {
                    plugin.SetLanguage(language);
                }
            }

            var visible = plugin.Launcher.Visible;
            using (ar.SettingRow("Launcher icon", "Drag it anywhere, right-click it for more. Hidden, it comes back here or from the server info bar."))
            {
                if (ar.Switch("##launcher", ref visible))
                {
                    plugin.Launcher.Visible = visible;
                }
            }

            var serverInfo = plugin.ServerEntry.Shown;
            using (ar.SettingRow("Server info bar", "The entry beside the zone name and the clock at the top of the screen. Hidden, the gallery still opens with /arsenalgallery or the launcher icon."))
            {
                if (ar.Switch("##server-info", ref serverInfo))
                {
                    plugin.SetServerInfoShown(serverInfo);
                }
            }

            var anchored = plugin.Launcher.Anchored;
            using (ar.SettingRow("Launcher on the minimap", "Attached, it follows the minimap; off, it stays where you drag it."))
            {
                if (ar.Switch("##anchored", ref anchored))
                {
                    plugin.Launcher.Anchored = anchored;
                }
            }

            using (ar.SettingRow("Launcher position", "Puts the icon back at its starting place."))
            {
                if (ar.Button("Reset", ButtonKind.Tonal))
                {
                    plugin.Launcher.Reset();
                }
            }

            using (ar.SettingRow("Sounds", "A short sound when a fish becomes available."))
            {
                ar.Switch("##sound", ref sound);
            }

            using (ar.SettingRow("Refresh every", "Seconds between two checks of the fishing windows."))
            {
                ar.NumberField("##refresh", ref refresh, 5, 600, 5);
            }
        }

        ar.Gap();
        ar.Heading("What's new");
        ImGui.Dummy(new Vector2(0f, ar.Px(8f)));
        ar.WhatsNew(Notes, plugin.Configuration.LastSeenVersion);
        ImGui.Dummy(new Vector2(0f, ar.Px(8f)));
        if (ar.Button("Mark all as seen", ButtonKind.Tonal))
        {
            plugin.MarkSeen(Notes[0].Version);
        }
    }
}
