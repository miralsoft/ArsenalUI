namespace ArsenalUI;

public sealed partial class ArFrame
{
    /// <summary>
    /// The launcher's settings, the same in every plugin, ready to drop into a settings page: show
    /// the icon, lock its position, attach it to the minimap where it has an anchor, and reset the
    /// position. Each change raises the launcher's <see cref="LauncherIcon.StateChanged"/> once.
    /// </summary>
    /// <param name="launcher">The plugin's launcher icon.</param>
    public void LauncherSettings(LauncherIcon launcher)
    {
        ArgumentNullException.ThrowIfNull(launcher);
        ThrowIfClosed();
        var texts = host.Texts;
        var visible = launcher.Visible;
        using (SettingRow(texts.LauncherSettingShow, null, texts.LauncherSettingShowHelp))
        {
            if (Switch("##launcher-show", ref visible))
            {
                launcher.Visible = visible;
            }
        }

        using (DependsOn(visible, null, indent: true))
        {
            var locked = launcher.Locked;
            using (SettingRow(texts.LauncherLock))
            {
                if (Switch("##launcher-lock", ref locked))
                {
                    launcher.Locked = locked;
                }
            }

            if (launcher.Anchor is not null)
            {
                var anchored = launcher.Anchored;
                using (SettingRow(texts.LauncherAnchor))
                {
                    if (Switch("##launcher-anchor", ref anchored))
                    {
                        launcher.Anchored = anchored;
                    }
                }
            }

            using (SettingRow(texts.LauncherSettingPosition))
            {
                if (Button(texts.LauncherReset, ButtonKind.Tonal))
                {
                    launcher.Reset();
                }
            }
        }
    }
}
