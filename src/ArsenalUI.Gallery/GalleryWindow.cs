using System.Numerics;
using ArsenalUI.Core.Themes;
using ArsenalUI.Core.Tokens;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;

namespace ArsenalUI.Gallery;

/// <summary>Every component of the current contract in every state, under the chosen theme.</summary>
internal sealed class GalleryWindow : Window
{
    private static readonly string[] ComboItems = ["Limsa Lominsa", "Gridania", "Ul'dah"];

    private readonly ArsenalUi ui;
    private readonly ThemeDocument roundShape;
    private bool switchA = true;
    private bool switchB;
    private bool chipA = true;
    private bool chipB;
    private bool chipC;
    private bool round;
    private bool nativeCheck = true;
    private float slider = 0.4f;
    private int combo;
    private string input = "Text field";
    private int clicks;
    private double smoothedMicroseconds;
    private int pushedColors;

    public GalleryWindow(ArsenalUi ui)
        : base("ArsenalUI Gallery###ArsenalUI.Gallery.Main")
    {
        this.ui = ui;
        Size = new Vector2(760f, 820f);
        SizeCondition = ImGuiCond.FirstUseEver;
        roundShape = new ThemeDocument
        {
            Id = "gallery-round",
            Tokens = new Dictionary<string, TokenRule>(StringComparer.Ordinal)
            {
                ["shape.kind"] = new LiteralRule(TokenValue.FromChoice("round")),
            },
        };
    }

    /// <summary>
    /// The window background follows the theme. Pushed before the window begins and popped after it
    /// ends, in the same draw call; the window shell takes this over in phase 3.
    /// </summary>
    public override void PreDraw()
    {
        ImGui.PushStyleColor(ImGuiCol.WindowBg, ui.Style.Window);
        ImGui.PushStyleColor(ImGuiCol.Border, ui.Style.Edge);
        pushedColors = 2;
    }

    public override void PostDraw()
    {
        ImGui.PopStyleColor(pushedColors);
        pushedColors = 0;
    }

    public override void Draw()
    {
        using var ar = ui.BeginFrame();

        DrawThemeRow(ar);
        Spacer(ar);

        using (ar.Card("Buttons", emphasis: true))
        {
            if (ar.Button("Start"))
            {
                clicks++;
            }

            ImGui.SameLine();
            ar.Button("Tonal", ButtonKind.Tonal);
            ImGui.SameLine();
            ar.Button("House", ButtonKind.House);
            ImGui.SameLine();
            ar.Button("Text", ButtonKind.Text);
            ImGui.SameLine();
            ar.Button("Delete", ButtonKind.Danger);

            ar.Button("Start##disabled", ButtonKind.Fill, enabled: false);
            ImGui.SameLine();
            ar.Button("Tonal##disabled", ButtonKind.Tonal, enabled: false);
            ImGui.SameLine();
            ImGui.TextUnformatted($"Start clicked {clicks} times");
        }

        Spacer(ar);
        using (ar.Card("Switches and chips"))
        {
            ar.Switch("Show caught fish", ref switchA);
            ar.Switch("Only fish available now", ref switchB);
            ar.Chip("Ocean", ref chipA);
            ImGui.SameLine();
            ar.Chip("River", ref chipB);
            ImGui.SameLine();
            ar.Chip("Lake", ref chipC);
        }

        Spacer(ar);
        using (ar.Card("Markers"))
        {
            ar.Badge("ready", BadgeState.Ok);
            ImGui.SameLine();
            ar.Badge("waiting", BadgeState.Wait);
            ImGui.SameLine();
            ar.Badge("missing", BadgeState.Miss);
            ar.Badge("not yet", BadgeState.Neutral);
            ImGui.SameLine();
            ar.Badge("error", BadgeState.Danger);
            ImGui.SameLine();
            ar.Badge("2", BadgeState.Ok, compact: true);

            using (ar.Card())
            {
                ImGui.TextUnformatted("A card inside a card draws its outline only.");
            }
        }

        Spacer(ar);
        using (ar.Card("Stock ImGui widgets under the theme"))
        {
            ImGui.InputText("Input", ref input, 64);
            ImGui.Combo("Combo", ref combo, ComboItems, ComboItems.Length);
            ImGui.SliderFloat("Slider", ref slider, 0f, 1f);
            ImGui.Checkbox("Checkbox", ref nativeCheck);
        }

        Spacer(ar);
        DrawDiagnostics(ar);
    }

    private static void Spacer(ArFrame ar) => ImGui.Dummy(new Vector2(0f, ar.Px(ar.Style.SpaceUnit * 2f)));

    private void DrawThemeRow(ArFrame ar)
    {
        ar.Heading("Theme");
        foreach (var id in BuiltinThemes.Ids)
        {
            var selected = string.Equals(ui.Selection.ThemeId ?? ui.Options.DefaultThemeId, id, StringComparison.Ordinal);
            var name = ui.Registry.TryGet(id, out var document) ? document.Name : id;
            if (ar.Chip($"{name}##theme-{id}", ref selected))
            {
                ui.Select(ui.Selection with { ThemeId = id });
            }

            ImGui.SameLine();
        }

        ImGui.NewLine();
        if (ar.Switch("Round shape (a player override of one token)", ref round))
        {
            ui.Select(ui.Selection with { PlayerOverride = round ? roundShape : null });
        }
    }

    private void DrawDiagnostics(ArFrame ar)
    {
        // Smoothed over about a second, so the figure can be read while it moves.
        smoothedMicroseconds += (ui.LastFrameMicroseconds - smoothedMicroseconds) * 0.05;
        using (ar.Card("Diagnostics"))
        {
            ImGui.TextUnformatted($"Previous frame inside the ArsenalUI scope: {smoothedMicroseconds:0} µs");
            ImGui.TextUnformatted($"Plugin id: {ar.PluginId}   scale: {ar.Scale:0.00}   reduced motion: {ar.ReducedMotion}");
            if (ui.Diagnostics.Count == 0)
            {
                ar.Badge("theme clean", BadgeState.Ok, compact: true);
            }

            foreach (var diagnostic in ui.Diagnostics)
            {
                ar.Badge(diagnostic.Code, diagnostic.Severity == DiagnosticSeverity.Info ? BadgeState.Neutral : BadgeState.Wait, compact: true);
                ImGui.SameLine();
                ImGui.TextUnformatted(diagnostic.Message);
            }
        }
    }
}
