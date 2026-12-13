using System.Globalization;
using System.Numerics;
using ArsenalUI.Core.Colors;
using ArsenalUI.Core.Themes;
using ArsenalUI.Core.Tokens;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

/// <summary>
/// The theme editor a plugin may embed: every token of the contract, grouped by layer, with a
/// control that fits its kind, a search, reset per token and for all, contrast warnings at the
/// token they concern, and copy and paste as JSON. Changes are the player's override layer and
/// apply at once, so the whole plugin is the preview.
/// </summary>
/// <remarks>
/// Needs a plugin that allows a player choice (<see cref="ThemeOptions.AllowPlayerChoice"/>);
/// otherwise there is no player layer to edit. Store <see cref="ArsenalUi.Selection"/> on
/// <see cref="ArsenalUi.ThemeChanged"/>. While a value is dragged, the theme is resolved every
/// frame; that is an editor, not the draw path of a plugin in use.
/// </remarks>
public sealed class ThemeEditor
{
    private static readonly TokenLayer[] Layers = Enum.GetValues<TokenLayer>();

    private readonly ArsenalUi ui;
    private readonly ThemeEdit edit;
    private string search = string.Empty;
    private string? message;
    private bool messageIsError;

    /// <summary>Creates an editor over the player's current override.</summary>
    public ThemeEditor(ArsenalUi ui)
    {
        ArgumentNullException.ThrowIfNull(ui);
        this.ui = ui;
        edit = new ThemeEdit(TokenSchema.Default, ui.Selection.PlayerOverride?.Tokens);
    }

    /// <summary>How many tokens the player changed.</summary>
    public int ChangedCount => edit.Count;

    /// <summary>Draws the editor into the current region.</summary>
    public void Draw(ArFrame ar)
    {
        ArgumentNullException.ThrowIfNull(ar);
        var texts = ar.LibraryTexts;

        ar.SearchField("##editor-search", ref search, texts.EditorSearch);
        ImGui.Dummy(new Vector2(0f, ar.Px(8f)));
        ar.Caption(string.Format(CultureInfo.CurrentCulture, texts.EditorChanged, edit.Count));
        ImGui.SameLine(0f, ar.Px(16f));
        if (ar.Button(texts.EditorExport, ButtonKind.Tonal))
        {
            ImGui.SetClipboardText(Document().ToJson());
            Say(texts.EditorCopied, error: false);
        }

        ImGui.SameLine();
        if (ar.Button(texts.EditorImport, ButtonKind.Tonal))
        {
            Import(texts);
        }

        ImGui.SameLine();
        if (ar.Button(texts.EditorResetAll, ButtonKind.Text, enabled: edit.Count > 0))
        {
            edit.ResetAll();
            Apply();
        }

        if (message is not null)
        {
            ar.Badge(message, messageIsError ? BadgeState.Danger : BadgeState.Ok, compact: true);
        }

        foreach (var layer in Layers)
        {
            var headed = false;
            foreach (var definition in TokenSchema.Default.Definitions)
            {
                if (definition.Layer != layer || !Matches(definition))
                {
                    continue;
                }

                if (!headed)
                {
                    ar.Gap();
                    ar.Heading(layer.ToString());
                    headed = true;
                }

                DrawToken(ar, definition, texts);
            }
        }
    }

    private bool Matches(TokenDefinition definition) =>
        search.Length == 0
        || definition.Key.Contains(search, StringComparison.OrdinalIgnoreCase)
        || definition.Description.Contains(search, StringComparison.OrdinalIgnoreCase);

    private void DrawToken(ArFrame ar, TokenDefinition definition, Drawing.LibraryText texts)
    {
        var key = definition.Key;
        var theme = ui.Style.Theme;
        ImGui.PushID(key);
        using (ar.SettingRow(key, definition.Description))
        {
            switch (definition.Kind)
            {
                case TokenKind.Color:
                    {
                        var c = theme.Color(key);
                        var v = new Vector4(c.R, c.G, c.B, c.A);
                        if (ImGui.ColorEdit4("##color", ref v, ImGuiColorEditFlags.AlphaBar | ImGuiColorEditFlags.DisplayHex | ImGuiColorEditFlags.AlphaPreviewHalf))
                        {
                            Change(key, TokenValue.FromColor(new Rgba(v.X, v.Y, v.Z, v.W)));
                        }

                        break;
                    }

                case TokenKind.Number:
                    {
                        var value = theme.Number(key);
                        var min = definition.Min > float.MinValue ? definition.Min : 0f;
                        var max = definition.Max < float.MaxValue ? definition.Max : MathF.Max(100f, value * 2f);
                        if (ar.Slider("##number", ref value, min, max, "0.##"))
                        {
                            Change(key, TokenValue.FromNumber(value));
                        }

                        break;
                    }

                case TokenKind.Flag:
                    {
                        var flag = theme.Flag(key);
                        if (ar.Switch("##flag", ref flag))
                        {
                            Change(key, TokenValue.FromFlag(flag));
                        }

                        break;
                    }

                case TokenKind.Choice:
                    {
                        var choices = definition.Choices;
                        var index = Math.Max(0, IndexOf(choices, theme.Text(key)));
                        var changed = choices.Count <= 4 ? ar.SegmentedControl("##choice", ref index, choices) : ar.Combo("##choice", ref index, choices);
                        if (changed)
                        {
                            Change(key, TokenValue.FromChoice(choices[index]));
                        }

                        break;
                    }

                case TokenKind.Names:
                    {
                        var names = theme.Names(key);
                        for (var i = 0; i < Ornaments.Known.Count; i++)
                        {
                            var name = Ornaments.Known[i];
                            var on = IndexOf(names, name) >= 0;
                            if (i > 0)
                            {
                                ImGui.SameLine();
                            }

                            if (ar.Chip(name, ref on))
                            {
                                var next = on ? names.Append(name).ToList() : names.Where(n => n != name).ToList();
                                Change(key, TokenValue.FromNames(next));
                            }
                        }

                        break;
                    }

                default:
                    {
                        var text = theme.Text(key);
                        if (ar.TextField("##text", ref text, 64))
                        {
                            Change(key, TokenValue.FromText(text));
                        }

                        break;
                    }
            }

            foreach (var diagnostic in ui.Diagnostics)
            {
                if (diagnostic.Key == key && diagnostic.Code is DiagnosticCodes.ContrastLow or DiagnosticCodes.ContrastRejected)
                {
                    var rejected = diagnostic.Code == DiagnosticCodes.ContrastRejected;
                    ar.Badge(rejected ? texts.EditorContrastRejected : texts.EditorContrastLow, rejected ? BadgeState.Danger : BadgeState.Wait, compact: true);
                    ar.Tooltip(diagnostic.Message);
                }
            }

            if (edit.IsChanged(key) && ar.Button(texts.EditorReset, ButtonKind.Text))
            {
                edit.Reset(key);
                Apply();
            }
        }

        ImGui.PopID();
    }

    private void Change(string key, TokenValue value)
    {
        if (edit.Set(key, value))
        {
            Apply();
        }
    }

    private void Apply() => ui.Select(ui.Selection with { PlayerOverride = edit.Count == 0 ? null : Document() });

    private ThemeDocument Document() =>
        edit.ToDocument("player", "Player", ui.Selection.ThemeId ?? ui.Options.DefaultThemeId);

    private void Import(Drawing.LibraryText texts)
    {
        var diagnostics = new List<ThemeDiagnostic>();
        var document = ThemeDocument.Parse(ImGui.GetClipboardText() ?? string.Empty, TokenSchema.Default, diagnostics, "clipboard");
        if (document is null)
        {
            Say(texts.EditorImportFailed, error: true);
            return;
        }

        edit.Import(document);
        Apply();
        Say(texts.EditorImported, error: false);
    }

    private void Say(string text, bool error)
    {
        message = text;
        messageIsError = error;
    }

    private static int IndexOf(IReadOnlyList<string> list, string value)
    {
        for (var i = 0; i < list.Count; i++)
        {
            if (string.Equals(list[i], value, StringComparison.Ordinal))
            {
                return i;
            }
        }

        return -1;
    }
}
