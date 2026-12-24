using System.Numerics;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace ArsenalUI;

/// <summary>Another plugin this plugin uses, for <see cref="ArFrame.DependencyPanel(IReadOnlyList{PluginDependency})"/>.</summary>
/// <param name="InternalName">Its internal name, as Dalamud lists it.</param>
/// <param name="DisplayName">Its name for the player.</param>
public sealed record PluginDependency(string InternalName, string DisplayName)
{
    /// <summary>Whether this plugin cannot work without it; optional ones are marked as such.</summary>
    public bool Required { get; init; } = true;

    /// <summary>The oldest version that works, or null for any.</summary>
    public Version? MinimumVersion { get; init; }

    /// <summary>The URL of the custom repository it comes from, or null when it is in the main one.</summary>
    public string? RepositoryUrl { get; init; }

    /// <summary>What it is used for, shown under its name.</summary>
    public string? Purpose { get; init; }
}

/// <summary>Where one of the plugin's own checks stands, for <see cref="DependencyCheck"/>.</summary>
public enum CheckState
{
    /// <summary>Met.</summary>
    Ok,

    /// <summary>Not met.</summary>
    Failed,

    /// <summary>Not known yet, for example while waiting for another plugin to answer.</summary>
    Waiting,
}

/// <summary>
/// A check of the plugin's own in the <see cref="ArFrame.DependencyPanel(IReadOnlyList{PluginDependency}, IReadOnlyList{DependencyCheck})"/>,
/// drawn as a row of the same list with the same marks: for example that another plugin answers
/// its IPC, or that a setting of it is on.
/// </summary>
/// <param name="Label">What is checked, for the player.</param>
/// <param name="State">Where it stands.</param>
public sealed record DependencyCheck(string Label, CheckState State)
{
    /// <summary>What to do about it, shown under the label; null for nothing.</summary>
    public string? Help { get; init; }

    /// <summary>Whether the plugin cannot work while it is not met; optional ones are marked as such.</summary>
    public bool Required { get; init; } = true;

    /// <summary>The text of a button that fixes it, shown while it is not met; null for none.</summary>
    public string? FixLabel { get; init; }

    /// <summary>What the button does, for example opening the other plugin's settings.</summary>
    public Action? Fix { get; init; }
}

/// <summary>Where another plugin stands.</summary>
public enum DependencyState
{
    /// <summary>Installed, loaded and new enough.</summary>
    Ready,

    /// <summary>Not installed.</summary>
    Missing,

    /// <summary>Installed but not loaded.</summary>
    Disabled,

    /// <summary>Loaded but older than needed, or flagged outdated.</summary>
    Outdated,
}

/// <summary>Ends a <see cref="ArFrame.DependsOn(bool, string?)"/> block.</summary>
public readonly struct DependentScope : IDisposable
{
    private readonly ArFrame? frame;
    private readonly bool disabled;
    private readonly float indent;
    private readonly Drawing.ScopeMark mark;

    internal DependentScope(ArFrame frame, bool disabled, float indent, Drawing.ScopeMark mark)
    {
        this.mark = mark;
        this.frame = frame;
        this.disabled = disabled;
        this.indent = indent;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (frame is null)
        {
            return;
        }

        var there = mark.Return();
        if (disabled)
        {
            ImGui.EndDisabled();
        }

        if (indent > 0f)
        {
            if (there)
            {
                ImGui.Unindent(indent);
            }

            frame.LeaveDependent(indent);
        }
    }
}

public sealed partial class ArFrame
{
    /// <summary>The state of another plugin, read from Dalamud's list of installed plugins.</summary>
    public DependencyState DependencyStateOf(PluginDependency dependency)
    {
        ArgumentNullException.ThrowIfNull(dependency);
        foreach (var plugin in host.PluginInterface.InstalledPlugins)
        {
            if (!string.Equals(plugin.InternalName, dependency.InternalName, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!plugin.IsLoaded)
            {
                return DependencyState.Disabled;
            }

            return plugin.IsOutdated || (dependency.MinimumVersion is { } minimum && plugin.Version < minimum)
                ? DependencyState.Outdated
                : DependencyState.Ready;
        }

        return DependencyState.Missing;
    }

    /// <summary>
    /// The plugins this plugin uses and where each stands, with the way to fix it: install, enable
    /// or update opens Dalamud's installer at the right list, a custom repository can be copied and
    /// the repository settings opened, and a ready plugin with a window can be opened.
    /// </summary>
    /// <returns>True when every required plugin is ready.</returns>
    public bool DependencyPanel(IReadOnlyList<PluginDependency> dependencies) => DependencyPanel(dependencies, []);

    /// <summary>
    /// The plugins this plugin uses, as above, followed by the plugin's own <paramref name="checks"/>
    /// in the same list with the same marks.
    /// </summary>
    /// <returns>True when every required plugin is ready and every required check is met.</returns>
    public bool DependencyPanel(IReadOnlyList<PluginDependency> dependencies, IReadOnlyList<DependencyCheck> checks)
    {
        ArgumentNullException.ThrowIfNull(dependencies);
        ArgumentNullException.ThrowIfNull(checks);
        ThrowIfClosed();
        var allReady = true;
        var lineHeight = ImGui.GetTextLineHeight();
        var drawList = ImGui.GetWindowDrawList();
        ImGui.PushID("##dependencies");
        for (var i = 0; i < dependencies.Count; i++)
        {
            var dependency = dependencies[i];
            var state = DependencyStateOf(dependency);
            allReady &= state == DependencyState.Ready || !dependency.Required;
            ImGui.PushID(i);
            var min = ImGui.GetCursorScreenPos();
            var width = AvailableWidth();
            var mark = lineHeight * 0.8f;
            var markAt = min + new Vector2(0f, (lineHeight - mark) * 0.5f + Px(2f));
            switch (state)
            {
                case DependencyState.Ready:
                    Glyphs.Check(drawList, markAt, mark, Style.Ok.Text, Px(1.8f));
                    break;
                case DependencyState.Outdated:
                    Glyphs.Clock(drawList, markAt, mark, Style.Wait.Text, Px(1.4f));
                    break;
                default:
                    if (dependency.Required)
                    {
                        Glyphs.Cross(drawList, markAt, mark, Style.Danger.Text, Px(1.8f));
                    }
                    else
                    {
                        Glyphs.Diamond(drawList, markAt, mark, Style.TextMuted, filled: false, Px(1.3f));
                    }

                    break;
            }

            var textX = min.X + mark + Px(Style.SpaceUnit * 3f);
            ImGui.SetCursorScreenPos(new Vector2(textX, min.Y + Px(2f)));
            ImGui.BeginGroup();
            SafeText.Unformatted(dependency.DisplayName);
            ImGui.SameLine(0f, Px(Style.SpaceUnit * 2f));
            var (label, badge) = state switch
            {
                DependencyState.Ready => (host.Texts.DependencyReady, BadgeState.Ok),
                DependencyState.Outdated => (host.Texts.DependencyOutdated, BadgeState.Wait),
                DependencyState.Disabled => (host.Texts.DependencyDisabled, dependency.Required ? BadgeState.Danger : BadgeState.Neutral),
                _ => (host.Texts.DependencyMissing, dependency.Required ? BadgeState.Danger : BadgeState.Neutral),
            };
            Badge(label, badge, compact: true);
            if (!dependency.Required)
            {
                ImGui.SameLine(0f, Px(Style.SpaceUnit));
                Badge(host.Texts.DependencyOptional, BadgeState.Neutral, compact: true);
            }

            if (dependency.Purpose is { } purpose)
            {
                using var font = Font(FontRole.Small);
                ImGui.PushTextWrapPos(min.X + width - ImGui.GetWindowPos().X + ImGui.GetScrollX());
                SafeText.Colored(ImGui.ColorConvertU32ToFloat4(Style.TextMuted), purpose);
                ImGui.PopTextWrapPos();
            }

            // The way to fix it, or to open it.
            switch (state)
            {
                case DependencyState.Missing:
                    if (Button(host.Texts.DependencyInstall, ButtonKind.Tonal))
                    {
                        host.PluginInterface.OpenPluginInstallerTo(PluginInstallerOpenKind.AllPlugins, dependency.DisplayName);
                    }

                    if (dependency.RepositoryUrl is { } url)
                    {
                        ImGui.SameLine();
                        if (Button(host.Texts.DependencyCopyRepository, ButtonKind.Text))
                        {
                            ImGui.SetClipboardText(url);
                            currentWindow?.ShowToast(host.Texts.Copied, ToastKind.Success);
                        }

                        ImGui.SameLine();
                        if (Button(host.Texts.DependencyRepositorySettings, ButtonKind.Text))
                        {
                            host.PluginInterface.OpenDalamudSettingsTo(SettingsOpenKind.Experimental, null);
                        }
                    }

                    break;
                case DependencyState.Disabled:
                    if (Button(host.Texts.DependencyEnable, ButtonKind.Tonal))
                    {
                        host.PluginInterface.OpenPluginInstallerTo(PluginInstallerOpenKind.InstalledPlugins, dependency.DisplayName);
                    }

                    break;
                case DependencyState.Outdated:
                    if (Button(host.Texts.DependencyUpdate, ButtonKind.Tonal))
                    {
                        host.PluginInterface.OpenPluginInstallerTo(PluginInstallerOpenKind.UpdateablePlugins, dependency.DisplayName);
                    }

                    break;
                default:
                    var exposed = host.PluginInterface.InstalledPlugins.FirstOrDefault(p => string.Equals(p.InternalName, dependency.InternalName, StringComparison.OrdinalIgnoreCase));
                    if (exposed is { HasMainUi: true } && Button(host.Texts.DependencyOpen, ButtonKind.Text))
                    {
                        exposed.OpenMainUi();
                    }

                    break;
            }

            ImGui.EndGroup();
            ImGui.PopID();
            var bottom = ImGui.GetItemRectMax().Y + Px(Style.SpaceUnit * 2f);
            drawList.AddLine(new Vector2(min.X, bottom), new Vector2(min.X + width, bottom), Style.Rule, Px(1f));
            ImGui.SetCursorScreenPos(new Vector2(min.X, bottom + Px(Style.SpaceUnit * 2f)));
        }

        for (var i = 0; i < checks.Count; i++)
        {
            var check = checks[i];
            allReady &= check.State == CheckState.Ok || !check.Required;
            ImGui.PushID(1000 + i);
            DependencyCheckRow(check, drawList, lineHeight);
            ImGui.PopID();
        }

        ImGui.Dummy(Vector2.Zero);
        ImGui.PopID();
        return allReady;
    }

    private void DependencyCheckRow(DependencyCheck check, ImDrawListPtr drawList, float lineHeight)
    {
        var min = ImGui.GetCursorScreenPos();
        var width = AvailableWidth();
        var mark = lineHeight * 0.8f;
        var markAt = min + new Vector2(0f, ((lineHeight - mark) * 0.5f) + Px(2f));
        switch (check.State)
        {
            case CheckState.Ok:
                Glyphs.Check(drawList, markAt, mark, Style.Ok.Text, Px(1.8f));
                break;
            case CheckState.Waiting:
                Glyphs.Clock(drawList, markAt, mark, Style.Wait.Text, Px(1.4f));
                break;
            default:
                if (check.Required)
                {
                    Glyphs.Cross(drawList, markAt, mark, Style.Danger.Text, Px(1.8f));
                }
                else
                {
                    Glyphs.Diamond(drawList, markAt, mark, Style.TextMuted, filled: false, Px(1.3f));
                }

                break;
        }

        ImGui.SetCursorScreenPos(new Vector2(min.X + mark + Px(Style.SpaceUnit * 3f), min.Y + Px(2f)));
        ImGui.BeginGroup();
        SafeText.Unformatted(check.Label);
        ImGui.SameLine(0f, Px(Style.SpaceUnit * 2f));
        var (label, badge) = check.State switch
        {
            CheckState.Ok => (host.Texts.DependencyReady, BadgeState.Ok),
            CheckState.Waiting => (host.Texts.DependencyCheckWaiting, BadgeState.Wait),
            _ => (host.Texts.DependencyCheckFailed, check.Required ? BadgeState.Danger : BadgeState.Neutral),
        };
        Badge(label, badge, compact: true);
        if (!check.Required)
        {
            ImGui.SameLine(0f, Px(Style.SpaceUnit));
            Badge(host.Texts.DependencyOptional, BadgeState.Neutral, compact: true);
        }

        if (check.Help is { } help && check.State != CheckState.Ok)
        {
            using var font = Font(FontRole.Small);
            ImGui.PushTextWrapPos(min.X + width - ImGui.GetWindowPos().X + ImGui.GetScrollX());
            SafeText.Colored(ImGui.ColorConvertU32ToFloat4(Style.TextMuted), help);
            ImGui.PopTextWrapPos();
        }

        if (check.State == CheckState.Failed && check.FixLabel is { } fixLabel && check.Fix is { } fix && Button(fixLabel, ButtonKind.Tonal))
        {
            fix();
        }

        ImGui.EndGroup();
        var bottom = ImGui.GetItemRectMax().Y + Px(Style.SpaceUnit * 2f);
        drawList.AddLine(new Vector2(min.X, bottom), new Vector2(min.X + width, bottom), Style.Rule, Px(1f));
        ImGui.SetCursorScreenPos(new Vector2(min.X, bottom + Px(Style.SpaceUnit * 2f)));
    }

    /// <summary>
    /// Settings that only matter while another is on: indented under it and greyed out while
    /// <paramref name="enabled"/> is false, with <paramref name="reason"/> said once, instead of
    /// hiding them, so the player sees what turning the parent on would offer.
    /// </summary>
    /// <example><code>using (ar.DependsOn(config.Alarms, "Needs alarms on.")) { ar.Switch("Sound", ref config.Sound); }</code></example>
    public DependentScope DependsOn(bool enabled, string? reason = null) => DependsOn(enabled, reason, indent: true);

    /// <summary>
    /// Like <see cref="DependsOn(bool, string?)"/>, with the indent made optional: without it the
    /// content keeps its place whether enabled or not, for a control that is greyed only while a
    /// requirement is missing and does not sit under a parent setting.
    /// </summary>
    /// <param name="enabled">Whether the content can be used.</param>
    /// <param name="reason">Said once above the content while it cannot, or null.</param>
    /// <param name="indent">Whether the content is indented under the setting above it.</param>
    public DependentScope DependsOn(bool enabled, string? reason, bool indent)
    {
        ThrowIfClosed();
        var width = indent ? Px(Style.SpaceUnit * 6f) : 0f;
        if (width > 0f)
        {
            // ImGui reads an indent of 0 as its default spacing, so no indent means no call.
            ImGui.Indent(width);
            dependentIndent += width;
        }

        if (!enabled && reason is not null)
        {
            using var font = Font(FontRole.Small);
            SafeText.Colored(ImGui.ColorConvertU32ToFloat4(Style.TextMuted), reason);
        }

        if (!enabled)
        {
            ImGui.BeginDisabled();
        }

        return new DependentScope(this, !enabled, width, Drawing.ScopeMark.Here());
    }

    /// <summary>
    /// The setting for the plugin's own text size, 80 to 160 percent, with a reset; apply the value
    /// to <see cref="ArsenalUi.TextScale"/> and store it.
    /// </summary>
    /// <returns>True on the frame it changed.</returns>
    public bool TextScaleSetting(string label, ref float scale)
    {
        ArgumentNullException.ThrowIfNull(label);
        ThrowIfClosed();
        var changed = Slider(label, ref scale, 0.8f, 1.6f, "P0");
        if (MathF.Abs(scale - 1f) > 0.001f)
        {
            ImGui.SameLine();
            if (ToolIcon("##reset-scale", FontAwesomeIcon.Undo, host.Texts.EditorReset, true))
            {
                scale = 1f;
                changed = true;
            }
        }

        return changed;
    }
}
