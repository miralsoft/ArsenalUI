using System.Numerics;
using ArsenalUI.Core.Themes;
using ArsenalUI.Core.Tokens;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Windowing;

namespace ArsenalUI.Gallery;

/// <summary>Every component of the current contract in every state, under the chosen theme.</summary>
internal sealed class GalleryWindow : ArsenalWindow
{
    private static readonly string[] Cities = ["Limsa Lominsa", "Gridania", "Ul'dah", "Ishgard", "Kugane"];

    private readonly ThemeDocument roundShape;
    private readonly TitleButton notes;
    private bool switchA = true;
    private bool switchB;
    private bool chipA = true;
    private bool chipB;
    private bool chipC;
    private bool round;
    private bool nativeCheck = true;
    private float slider = 0.4f;
    private float volume = 70f;
    private int city;
    private int nativeCity;
    private string search = string.Empty;
    private string name = "Rotti Puppe";
    private string note = string.Empty;
    private string nativeInput = "Stock text input";
    private int clicks;
    private double smoothedMicroseconds;

    public GalleryWindow(ArsenalUi ui)
        : base(ui, "ArsenalUI Gallery", "main")
    {
        Subtitle = "contract v1";
        Size = new Vector2(980f, 720f);
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints { MinimumSize = new Vector2(640f, 420f) };

        Navigation.Add(new NavItem("Overview", FontAwesomeIcon.Home));
        Navigation.Add(new NavItem("Buttons", FontAwesomeIcon.HandPointer));
        Navigation.Add(new NavItem("Inputs", FontAwesomeIcon.SlidersH));
        Navigation.Add(new NavItem("Markers", FontAwesomeIcon.Tags) { Count = 5 });
        Navigation.Add(new NavItem("Theme", FontAwesomeIcon.Palette));
        Navigation.Add(new NavItem("Diagnostics", FontAwesomeIcon.InfoCircle));

        notes = new TitleButton(FontAwesomeIcon.Star, "Notes (click to mark as read)", () => notes!.Attention = !notes.Attention) { Attention = true };
        Buttons.Add(new TitleButton(FontAwesomeIcon.Cog, "Settings: opens the Theme page", () => Page = 4));
        Buttons.Add(notes);

        roundShape = new ThemeDocument
        {
            Id = "gallery-round",
            Tokens = new Dictionary<string, TokenRule>(StringComparer.Ordinal)
            {
                ["shape.kind"] = new LiteralRule(TokenValue.FromChoice("round")),
            },
        };
    }

    protected override bool HasStatusBar => true;

    protected override void DrawContent(ArFrame ar)
    {
        switch (Page)
        {
            case 1:
                DrawButtons(ar);
                break;
            case 2:
                DrawInputs(ar);
                break;
            case 3:
                DrawMarkers(ar);
                break;
            case 4:
                DrawTheme(ar);
                break;
            case 5:
                DrawDiagnostics(ar);
                break;
            default:
                DrawOverview(ar);
                break;
        }
    }

    protected override void DrawStatus(ArFrame ar)
    {
        smoothedMicroseconds += (Ui.LastFrameMicroseconds - smoothedMicroseconds) * 0.05;
        var theme = Ui.Registry.TryGet(Ui.Selection.ThemeId ?? Ui.Options.DefaultThemeId, out var document) ? document.Name : "?";
        ImGui.TextUnformatted($"Theme {theme}{(round ? ", round" : string.Empty)}");
        ImGui.SameLine(0f, ar.Px(24f));
        ImGui.TextUnformatted($"{smoothedMicroseconds:0} µs per frame");
        ImGui.SameLine(0f, ar.Px(24f));
        ImGui.TextUnformatted($"scale {ar.Scale:0.00}");
    }

    private void DrawOverview(ArFrame ar)
    {
        ar.Display("Overview", "One theme drives every part of this window: shape, colour, size, type and ornament.");
        ar.SearchField("search", ref search, "Search fish, places, bait");
        ar.Gap();

        using (ar.Card("Today", emphasis: true))
        {
            ar.Paragraph("Three fish are ready right now. The next window opens in 12 minutes.");
            ImGui.Dummy(new Vector2(0f, ar.Px(8f)));
            ar.Badge("ready", BadgeState.Ok);
            ImGui.SameLine();
            ar.Badge("waiting", BadgeState.Wait);
            ImGui.SameLine();
            ar.Badge("missing bait", BadgeState.Miss);
            ImGui.Dummy(new Vector2(0f, ar.Px(8f)));
            if (ar.Button("Start fishing"))
            {
                clicks++;
            }

            ImGui.SameLine();
            ar.Button("Show route", ButtonKind.Tonal);
        }

        ar.Gap();
        using (ar.Card("Filters"))
        {
            ar.Chip("Ocean", ref chipA);
            ImGui.SameLine();
            ar.Chip("River", ref chipB);
            ImGui.SameLine();
            ar.Chip("Lake", ref chipC);
            ImGui.Dummy(new Vector2(0f, ar.Px(6f)));
            ar.Switch("Only fish available now", ref switchB);
        }
    }

    private void DrawButtons(ArFrame ar)
    {
        ar.Display("Buttons", "Five kinds from strongest to quietest. Disabled buttons lose their fill, not only their colour.");
        using (ar.Card("Kinds", emphasis: true))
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
            ImGui.Dummy(new Vector2(0f, ar.Px(6f)));
            ar.Caption($"Start clicked {clicks} times");
        }

        ar.Gap();
        using (ar.Card("Disabled"))
        {
            ar.Button("Start##disabled", ButtonKind.Fill, enabled: false);
            ImGui.SameLine();
            ar.Button("Tonal##disabled", ButtonKind.Tonal, enabled: false);
            ImGui.SameLine();
            ar.Button("House##disabled", ButtonKind.House, enabled: false);
        }
    }

    private void DrawInputs(ArFrame ar)
    {
        ar.Display("Inputs", "Labels sit above their fields, so a long label never squeezes the field.");
        using (ar.Card("Fields"))
        {
            ar.TextField("Character name", ref name, 64);
            ImGui.Dummy(new Vector2(0f, ar.Px(10f)));
            ar.TextField("Note", ref note, 256, "Anything you want to remember");
            ImGui.Dummy(new Vector2(0f, ar.Px(10f)));
            ar.Combo("Home city", ref city, Cities);
            ImGui.Dummy(new Vector2(0f, ar.Px(10f)));
            ar.Slider("Share of the route", ref slider, 0f, 1f, "P0");
            ImGui.Dummy(new Vector2(0f, ar.Px(10f)));
            ar.Slider("Volume", ref volume, 0f, 100f, "0");
        }

        ar.Gap();
        using (ar.Card("Switches"))
        {
            ar.Switch("Show caught fish", ref switchA);
            ar.Switch("Only fish available now", ref switchB);
        }

        ar.Gap();
        using (ar.Card("Stock ImGui widgets under the theme"))
        {
            ar.Paragraph("Not every widget has an ArsenalUI counterpart yet. These are ImGui's own, coloured by the theme.");
            ImGui.Dummy(new Vector2(0f, ar.Px(6f)));
            ImGui.SetNextItemWidth(ar.Px(260f));
            ImGui.InputText("Input", ref nativeInput, 64);
            ImGui.SetNextItemWidth(ar.Px(260f));
            ImGui.Combo("Combo", ref nativeCity, Cities, Cities.Length);
            ImGui.Checkbox("Checkbox", ref nativeCheck);
        }
    }

    private static void DrawMarkers(ArFrame ar)
    {
        ar.Display("Markers", "Each state has its own icon as well as its own colour. Not yet is grey, never red.");
        using (ar.Card("States"))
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
        }

        ar.Gap();
        using (ar.Card("Nested"))
        {
            ar.Paragraph("A card inside a card draws its outline only.");
            ImGui.Dummy(new Vector2(0f, ar.Px(6f)));
            using (ar.Card())
            {
                ar.Badge("inside", BadgeState.Neutral, compact: true);
            }
        }
    }

    private void DrawTheme(ArFrame ar)
    {
        ar.Display("Theme", "The plugin decides which themes a player may pick. This gallery offers both presets.");
        using (ar.Card("Preset", emphasis: true))
        {
            foreach (var id in BuiltinThemes.Ids)
            {
                var selected = string.Equals(Ui.Selection.ThemeId ?? Ui.Options.DefaultThemeId, id, StringComparison.Ordinal);
                var name = Ui.Registry.TryGet(id, out var document) ? document.Name : id;
                if (ar.Chip($"{name}##theme-{id}", ref selected))
                {
                    Ui.Select(Ui.Selection with { ThemeId = id });
                }

                ImGui.SameLine();
            }

            ImGui.NewLine();
            ImGui.Dummy(new Vector2(0f, ar.Px(6f)));
            if (ar.Switch("Round shape (a player override of one token)", ref round))
            {
                Ui.Select(Ui.Selection with { PlayerOverride = round ? roundShape : null });
            }
        }
    }

    private void DrawDiagnostics(ArFrame ar)
    {
        ar.Display("Diagnostics", "What the library measured and what it ignored while loading themes.");
        using (ar.Card("Frame"))
        {
            ar.Paragraph($"The ArsenalUI frame scope of this window took {smoothedMicroseconds:0} µs on average.");
            ar.Paragraph($"Plugin id {ar.PluginId}, interface scale {ar.Scale:0.00}, reduced motion {ar.ReducedMotion}.");
        }

        ar.Gap();
        using (ar.Card("Theme"))
        {
            if (Ui.Diagnostics.Count == 0)
            {
                ar.Badge("theme clean", BadgeState.Ok, compact: true);
            }

            foreach (var diagnostic in Ui.Diagnostics)
            {
                ar.Badge(diagnostic.Code, diagnostic.Severity == DiagnosticSeverity.Info ? BadgeState.Neutral : BadgeState.Wait, compact: true);
                ImGui.SameLine();
                ImGui.TextUnformatted(diagnostic.Message);
            }
        }
    }
}
