using Dalamud.Bindings.ImGui;

namespace ArsenalUI.Gallery;

/// <summary>What Eorzea Arsenal found on preview 18 in the search of its settings (item 85).</summary>
internal sealed partial class Release13Polish
{
    private string headingSearch = "su";
    private bool sundreamOn = true;
    private bool characterOn = true;
    private bool overlayOn;

    private void SearchUnderHeadings(ArFrame ar)
    {
        ar.Gap();
        ar.SettingsSearch("##search85", ref headingSearch, "Search these settings, for example: su");
        using (ar.Card("Settings under headings"))
        {
            ar.Heading("Characters");
            ImGui.SameLine();
            ar.HelpMarker("This question mark stays with its heading while the settings are searched.");
            using (ar.SettingRow("Sundream Eorzea"))
            {
                ar.Switch("##sundream85", ref sundreamOn);
            }

            using (ar.SettingRow("Rotti Puppe", "Not found by the search, so it takes no room."))
            {
                ar.Switch("##rotti85", ref characterOn);
            }

            ar.Heading("Display");
            ImGui.SameLine();
            ar.Badge("New", BadgeState.Ok);
            using (ar.SettingRow("Overlay over the summary"))
            {
                ar.Switch("##overlay85", ref overlayOn);
            }
        }

        ar.SettingsSearchEnd();
        ar.Caption("Each row starts under its heading, with the search and without it, and nothing moves from one frame to the next.");
    }
}
