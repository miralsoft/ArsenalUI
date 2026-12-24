namespace ArsenalUI.Gallery;

/// <summary>Group B: settings rows.</summary>
internal sealed partial class Release13Polish
{
    private static readonly string[] Displays = ["Compact", "Detailed"];

    private readonly ConsentItem[] consent =
    [
        new("Character name", "Used to match your uploads to your character on the website.", true) { Required = true },
        new("Gear and inventory", "Lets the website show your sets and what is missing for your best in slot.", true),
        new("Play times", "Helps the team planner suggest times when your static is online."),
    ];

    private bool includeRetainers = true;
    private bool includeHelpers = true;
    private int bisDisplay;
    private string apiUrl = "https://api.example.org/v2/";

    private void SettingsRows(ArFrame ar)
    {
        ar.Gap();
        using (ar.Card("Settings rows"))
        {
            using (ar.SettingRow("Include retainers", null, "Counts what your retainers hold."))
            {
                ar.Switch("##retainers13", ref includeRetainers);
                if (ar.SettingAction("Sync collection again"))
                {
                    window.ShowToast("Collection synced.", ToastKind.Info);
                }
            }

            using (ar.DependsOn(includeRetainers))
            {
                using (ar.SettingRow("Include helpers"))
                {
                    ar.Switch("##helpers13", ref includeHelpers);
                }

                using (ar.SettingRow("Display"))
                {
                    ar.Combo("##bis13", ref bisDisplay, Displays);
                }
            }

            ar.SettingTextField("API base URL", null, ref apiUrl);
            ar.Caption("A child row indents only its name: its control and rule stay in the parent's column. The action keeps the group gap from its switch; a text setting starts its field right after the name.");
        }

        ar.Gap();
        using (ar.Card("Consent"))
        {
            ar.ConsentPanel("##consent13", consent);
            ar.Caption("Each description stands behind the \"?\" after its name, as on settings rows.");
        }
    }
}
