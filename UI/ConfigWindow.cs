using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.FontIdentifier;
using Dalamud.Interface.ImGuiFontChooserDialog;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;
using PrettyFly.Configuration;

namespace PrettyFly;

public class ConfigWindow : Window
{
    private readonly Configuration.Configuration _config;
    private readonly FlyTextManager _flyTextManager;
    private readonly FontManager _fontManager;
    private readonly IDalamudPluginInterface _pluginInterface;
    private readonly UiBuilder _uiBuilder;
    private readonly ZoneOverlay _zoneOverlay;
    private FlyTextTypeConfig? _chooserTarget;
    private SingleFontChooserDialog? _fontChooser;
    private string _portabilityStatus = string.Empty;
    private double _portabilityStatusUntil;

    public ConfigWindow(Configuration.Configuration config, IDalamudPluginInterface pluginInterface,
        ZoneOverlay zoneOverlay, FontManager fontManager, FlyTextManager flyTextManager)
        : base("PrettyFly Config")
    {
        _config = config;
        _pluginInterface = pluginInterface;
        _zoneOverlay = zoneOverlay;
        _fontManager = fontManager;
        _uiBuilder = (UiBuilder) pluginInterface.UiBuilder;
        _flyTextManager = flyTextManager;
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(400, 300),
            MaximumSize = new Vector2(600, 800)
        };
    }

    public override void Draw()
    {
        var changed = ResolvePendingFontSelector();

        using (var bar = ImRaii.TabBar("PrettyFlyTabs"))
        {
            if (!bar) return;

            changed |= DrawGeneralTab();
            changed |= TypeTab("Auto-Attacks", _config.AutoAttackConfig, false);
            changed |= TypeTab("Abilities", _config.AbilityConfig);
            changed |= TypeTab("DoTs", _config.DoTConfig);
            changed |= DrawHealsTab();
            changed |= TypeTab("HoTs", _config.HoTConfig);
            changed |= DrawIncomingDamageTab();
            changed |= DrawBuffsDebuffsTab();
        }

        if (changed)
            _config.Save(_pluginInterface);
    }

    private bool ResolvePendingFontSelector()
    {
        if (_fontChooser is not {ResultTask.IsCompleted: true}) return false;

        var changed = false;
        if (!_fontChooser.ResultTask.IsCanceled)
        {
            var spec = _fontChooser.ResultTask.Result;
            _fontManager.ReleaseHandle(_chooserTarget!.CustomFont);
            _chooserTarget.CustomFont = spec with {SizePx = FontManager.AtlasBakedSize};
            _chooserTarget.FontSize = Math.Clamp(spec.SizePx, 8f, 72f);
            changed = true;
        }

        _fontChooser = null;
        _chooserTarget = null;
        return changed;
    }

    private bool DrawGeneralTab()
    {
        using var tab = ImRaii.TabItem("General");
        if (!tab) return false;

        ImGui.Spacing();
        var changed = false;
        changed |= Check("Enabled", () => _config.Enabled, v => _config.Enabled = v);
        changed |= Check("Suppress Native FlyText", () => _config.SuppressNative, v => _config.SuppressNative = v);
        changed |= Check("Truncate Large Numbers (10k+)",
            () => _config.TruncateLargeNumbers, v => _config.TruncateLargeNumbers = v);

        Divider();
        changed |= Check("Quiet Mode (immune hits only)", () => _config.QuietMode, v => _config.QuietMode = v);

        Divider();
        ImGui.TextDisabled("Filter native FlyText that doesn't involve you:");
        changed |= Check("Filter all bystander FlyText (everything not involving you)",
            () => _config.FilterAllBystanders, v => _config.FilterAllBystanders = v);

        using (ImRaii.Disabled(_config.FilterAllBystanders))
        using (ImRaii.PushIndent())
        {
            changed |= Check("Filter NPC → NPC",
                () => _config.FilterNpcToNpc, v => _config.FilterNpcToNpc = v);
            changed |= Check("Filter Party → NPC",
                () => _config.FilterPartyToNpc, v => _config.FilterPartyToNpc = v);
            changed |= Check("Filter Other Players → NPC",
                () => _config.FilterOtherPlayersToNpc, v => _config.FilterOtherPlayersToNpc = v);
            changed |= Check("Filter Other Players → Other Players",
                () => _config.FilterOtherPlayersToOtherPlayers,
                v => _config.FilterOtherPlayersToOtherPlayers = v);
        }

        changed |= Check("Show Companion FlyText (pets and chocobo, bypasses bystander filters)",
            () => _config.ShowCompanionFlyText, v => _config.ShowCompanionFlyText = v);

        Divider();
        changed |= Drag("FlyText Y Offset", () => _config.NameplateYOffset, v => _config.NameplateYOffset = v,
            0.5f, -200f, 200f, "%.0f px");

        Divider();
        changed |= Drag("FlyText Lifespan", () => _config.EntryLifetime, v => _config.EntryLifetime = v,
            0.05f, 0.5f, 10f, "%.1f s");
        changed |= Drag("Float Speed (default)", () => _config.FloatSpeed, v => _config.FloatSpeed = v,
            1f, 0f, 500f, "%.0f px/s");

        Divider();
        DrawZoneEditorRow();

        Divider();
        if (ImGui.CollapsingHeader("Damage Colors"))
            changed |= DrawDamageColors();

        Divider();
        if (ImGui.CollapsingHeader("Import / Export"))
            changed |= DrawPortability();

        return changed;
    }

    private bool DrawPortability()
    {
        ImGui.Spacing();
        ImGui.TextDisabled("Share or back up your full configuration as a single string.");
        ImGui.Spacing();

        if (ImGui.Button("Export to Clipboard"))
        {
            ImGui.SetClipboardText(ConfigPortability.Export(_config));
            SetPortabilityStatus("Copied to clipboard.");
        }

        ImGui.SameLine();
        if (ImGui.Button("Import from Clipboard"))
        {
            var clipboard = ImGui.GetClipboardText();
            if (!ConfigPortability.TryImport(clipboard, out var imported, out var error))
            {
                SetPortabilityStatus($"Import failed: {error}");
                return false;
            }

            var resetCount = ConfigPortability.ValidateFonts(imported!);
            ConfigPortability.ApplyTo(_config, imported!, _fontManager);
            SetPortabilityStatus(resetCount > 0
                ? $"Imported. {resetCount} missing font(s) reset to default."
                : "Imported.");
            return true;
        }

        if (!(ImGui.GetTime() < _portabilityStatusUntil) || _portabilityStatus.Length <= 0) return false;

        ImGui.Spacing();
        ImGui.TextDisabled(_portabilityStatus);

        return false;
    }

    private void SetPortabilityStatus(string message)
    {
        _portabilityStatus = message;
        _portabilityStatusUntil = ImGui.GetTime() + 5.0;
    }

    private void DrawZoneEditorRow()
    {
        ImGui.TextDisabled("Zone Editor");
        ImGui.SameLine();
        var editing = _zoneOverlay.IsOpen;
        using (ImRaii.PushColor(ImGuiCol.Button, new Vector4(0.6f, 0.2f, 0.2f, 1f), editing))
        {
            if (ImGui.SmallButton(editing ? "Stop Editing" : "Edit on Screen"))
                _zoneOverlay.IsOpen = !_zoneOverlay.IsOpen;
        }
        ImGui.SameLine();
        if (ImGui.SmallButton("Test")) _flyTextManager.SpawnTest();
    }

    private bool DrawDamageColors()
    {
        var changed = false;
        ImGui.Spacing();
        ImGui.TextDisabled("Used when Color Mode is 'By Attack Type' on a type tab.");
        ImGui.Spacing();

        ImGui.TextUnformatted("Attack Type");
        using (ImRaii.PushIndent())
        {
            changed |= ColorEdit("Physical", ref _config.AttackTypeColorPhysical);
            changed |= ColorEdit("Magic (unaspected)", ref _config.AttackTypeColorMagic);
            changed |= ColorEdit("Darkness", ref _config.AttackTypeColorDarkness);
        }

        ImGui.Spacing();
        ImGui.TextUnformatted("Element (overrides Attack Type)");
        using (ImRaii.PushIndent())
        {
            changed |= ColorEdit("Fire", ref _config.ElementColorFire);
            changed |= ColorEdit("Ice", ref _config.ElementColorIce);
            changed |= ColorEdit("Wind", ref _config.ElementColorWind);
            changed |= ColorEdit("Earth", ref _config.ElementColorEarth);
            changed |= ColorEdit("Thunder", ref _config.ElementColorThunder);
            changed |= ColorEdit("Water", ref _config.ElementColorWater);
            changed |= ColorEdit("Holy", ref _config.ElementColorHoly);
        }
        return changed;
    }

    private bool DrawHealsTab()
    {
        using var tab = ImRaii.TabItem("Heals");
        if (!tab) return false;

        ImGui.Spacing();
        var changed = Check("Attach to Player Nameplate",
            () => _config.AttachIncomingHealToNameplate, v => _config.AttachIncomingHealToNameplate = v);

        if (!_config.AttachIncomingHealToNameplate)
        {
            ImGui.Spacing();
            ImGui.TextDisabled("Heal Zone");
            changed |= DrawZone(_config.IncomingHealZone);
        }
        else
        {
            Divider();
            changed |= DrawTypeConfig(_config.IncomingHealConfig);
        }

        return changed;
    }

    private bool DrawIncomingDamageTab()
    {
        using var tab = ImRaii.TabItem("Incoming Damage");
        if (!tab) return false;

        ImGui.Spacing();
        var changed = DrawTypeConfig(_config.IncomingDamageConfig);
        ImGui.Spacing();
        ImGui.TextDisabled("Zone");
        changed |= DrawZone(_config.IncomingDamageZone);
        return changed;
    }

    private bool DrawBuffsDebuffsTab()
    {
        using var tab = ImRaii.TabItem("Buffs / Debuffs");
        if (!tab) return false;

        ImGui.Spacing();
        var changed = DrawCollapsibleTypeConfig("Buffs", "buff", _config.BuffConfig);
        ImGui.Spacing();
        changed |= DrawCollapsibleTypeConfig("Debuffs", "debuff", _config.DebuffConfig);

        ImGui.Spacing();
        ImGui.TextDisabled("Zone");
        changed |= DrawZone(_config.IncomingBuffDebuffZone);
        return changed;
    }

    private bool DrawCollapsibleTypeConfig(string header, string id, FlyTextTypeConfig cfg)
    {
        if (!ImGui.CollapsingHeader(header)) return false;
        ImGui.Spacing();
        using var pushed = ImRaii.PushId(id);
        return DrawTypeConfig(cfg, showColorMode: false, showCritOptions: false, showFadingOption: true);
    }

    private bool TypeTab(string name, FlyTextTypeConfig cfg, bool showIcon = true,
        bool showColorMode = true, bool showCritOptions = true, bool showFadingOption = false)
    {
        using var tab = ImRaii.TabItem(name);
        if (!tab) return false;
        ImGui.Spacing();
        return DrawTypeConfig(cfg, showIcon, showColorMode, showCritOptions, showFadingOption);
    }

    private bool DrawTypeConfig(FlyTextTypeConfig cfg, bool showIcon = true, bool showColorMode = true,
        bool showCritOptions = true, bool showFadingOption = false)
    {
        var changed = Check("Hide", () => cfg.Hidden, v => cfg.Hidden = v);

        if (showFadingOption)
            changed |= Check("Hide Fading Message", () => cfg.HideFading, v => cfg.HideFading = v);

        ImGui.Spacing();
        using var disabled = ImRaii.Disabled(cfg.Hidden);

        ImGui.Separator();
        ImGui.TextDisabled("Display");
        ImGui.Spacing();

        changed |= DrawFontPicker(cfg);
        changed |= Drag("Font Size", () => cfg.FontSize, v => cfg.FontSize = v, 0.5f, 8f, 72f, "%.0f px");

        if (showColorMode)
            changed |= EnumCombo("Color Mode", () => (int) cfg.ColorMode, v => cfg.ColorMode = (ColorMode) v,
                "Custom\0By Attack Type\0");

        if (!showColorMode || cfg.ColorMode == ColorMode.Custom)
            changed |= ColorEdit("Color", ref cfg.Color);

        ImGui.Spacing();
        ImGui.Separator();
        ImGui.TextDisabled("Customization");
        ImGui.Spacing();

        changed |= EnumCombo("Animation", () => (int) cfg.AnimationType, v => cfg.AnimationType = (AnimationType) v,
            "Vertical\0Fountain\0Float\0");

        if (cfg.AnimationType == AnimationType.Fountain)
        {
            using var indent = ImRaii.PushIndent();
            changed |= Drag("Fountain Width", () => cfg.FountainSpread, v => cfg.FountainSpread = v,
                1f, 0f, 500f, "%.0f px/s");
        }

        ImGui.Spacing();

        if (showIcon)
            changed |= Check("Show Icon", () => cfg.ShowIcon, v => cfg.ShowIcon = v);

        if (showCritOptions)
        {
            changed |= Check("Emphasize Crits", () => cfg.MakeCritsBigger, v => cfg.MakeCritsBigger = v);
            if (cfg.MakeCritsBigger)
            {
                using var indent = ImRaii.PushIndent();
                changed |= Drag("Scale", () => cfg.CritScale, v => cfg.CritScale = v, 0.05f, 1.0f, 3.0f, "%.2fx");
            }
        }

        changed |= Check("Speed Override", () => cfg.OverrideFloatSpeed, v => cfg.OverrideFloatSpeed = v);
        if (cfg.OverrideFloatSpeed)
        {
            using var indent = ImRaii.PushIndent();
            changed |= Drag("Float Speed", () => cfg.FloatSpeed, v => cfg.FloatSpeed = v, 1f, 0f, 500f, "%.0f px/s");
        }

        return changed;
    }

    private bool DrawFontPicker(FlyTextTypeConfig cfg)
    {
        ImGui.TextUnformatted("Font:");
        ImGui.SameLine();
        ImGui.TextDisabled(cfg.CustomFont != null ? FontFamilyName(cfg.CustomFont) : "Miedinger (Default)");
        ImGui.SameLine();
        if (ImGui.SmallButton("Choose..."))
        {
            _fontChooser = SingleFontChooserDialog.CreateAuto(_uiBuilder);
            if (cfg.CustomFont != null)
                _fontChooser.SelectedFont = cfg.CustomFont with {SizePx = cfg.FontSize};
            _chooserTarget = cfg;
        }

        if (cfg.CustomFont == null) return false;

        ImGui.SameLine();
        if (!ImGui.SmallButton("Reset")) return false;

        _fontManager.ReleaseHandle(cfg.CustomFont);
        cfg.CustomFont = null;
        return true;
    }

    private static bool Check(string label, Func<bool> get, Action<bool> set)
    {
        var v = get();
        if (!ImGui.Checkbox(label, ref v)) return false;
        set(v);
        return true;
    }

    private static bool Drag(string label, Func<float> get, Action<float> set,
        float speed, float min, float max, string fmt, float width = 150f)
    {
        var v = get();
        ImGui.SetNextItemWidth(width);
        if (!ImGui.DragFloat(label, ref v, speed, min, max, fmt)) return false;
        set(v);
        return true;
    }

    private static bool EnumCombo(string label, Func<int> get, Action<int> set, string options, float width = 150f)
    {
        var current = get();
        var items = options.Split('\0', StringSplitOptions.RemoveEmptyEntries);
        var preview = current >= 0 && current < items.Length ? items[current] : string.Empty;

        ImGui.SetNextItemWidth(width);
        using var combo = ImRaii.Combo(label, preview);
        if (!combo) return false;

        var changed = false;
        for (var i = 0; i < items.Length; i++)
        {
            if (!ImGui.Selectable(items[i], i == current)) continue;
            set(i);
            changed = true;
        }
        return changed;
    }

    private static void Divider()
    {
        ImGui.Spacing();
        ImGui.Separator();
        ImGui.Spacing();
    }

    private static string FontFamilyName(SingleFontSpec spec)
    {
        var s = spec.FontId.ToString() ?? string.Empty;
        var i = s.LastIndexOf(':');
        return i >= 0 ? s[(i + 1)..] : s;
    }

    private static bool ColorEdit(string label, ref uint color)
    {
        var v = UintToVec4(color);
        if (!ImGui.ColorEdit4(label, ref v)) return false;
        color = Vec4ToUint(v);
        return true;
    }

    private static Vector4 UintToVec4(uint c)
    {
        return new Vector4(
            (c & 0xFF) / 255f,
            ((c >> 8) & 0xFF) / 255f,
            ((c >> 16) & 0xFF) / 255f,
            ((c >> 24) & 0xFF) / 255f);
    }

    private static uint Vec4ToUint(Vector4 v)
    {
        return ((uint) (v.W * 255f) << 24) |
               ((uint) (v.Z * 255f) << 16) |
               ((uint) (v.Y * 255f) << 8) |
               (uint) (v.X * 255f);
    }

    private static bool DrawZone(FlyTextZone zone)
    {
        var changed = false;
        var x = zone.X;
        var y = zone.Y;

        ImGui.SetNextItemWidth(120);
        if (ImGui.DragFloat("X##zone", ref x, 1f, 0f, 9999f, "%.0f"))
        {
            zone.X = x;
            changed = true;
        }

        ImGui.SameLine();
        ImGui.SetNextItemWidth(120);
        if (ImGui.DragFloat("Y##zone", ref y, 1f, 0f, 9999f, "%.0f"))
        {
            zone.Y = y;
            changed = true;
        }

        return changed;
    }
}
