using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.FontIdentifier;
using Dalamud.Interface.ImGuiFontChooserDialog;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;
using PrettyFly.Configuration;

namespace PrettyFly;

public class ConfigWindow : Window
{
    private readonly Configuration.Configuration _config;
    private readonly IDalamudPluginInterface _pluginInterface;
    private readonly ZoneOverlay _zoneOverlay;
    private readonly FontManager _fontManager;
    private readonly UiBuilder _uiBuilder;
    private readonly FlyTextManager _flyTextManager;
    private SingleFontChooserDialog? _fontChooser;
    private FlyTextTypeConfig? _chooserTarget;

    public ConfigWindow(Configuration.Configuration config, IDalamudPluginInterface pluginInterface, ZoneOverlay zoneOverlay, FontManager fontManager, FlyTextManager flyTextManager)
        : base("PrettyFly Config")
    {
        _config = config;
        _pluginInterface = pluginInterface;
        _zoneOverlay = zoneOverlay;
        _fontManager = fontManager;
        _uiBuilder = (UiBuilder)pluginInterface.UiBuilder;
        _flyTextManager = flyTextManager;
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(360, 300),
            MaximumSize = new Vector2(600, 800),
        };
    }

    public override void Draw()
    {
        var changed = false;

        // Resolve pending font chooser result
        if (_fontChooser != null && _fontChooser.ResultTask.IsCompleted)
        {
            if (!_fontChooser.ResultTask.IsCanceled)
            {
                var spec = _fontChooser.ResultTask.Result;
                _fontManager.ReleaseHandle(_chooserTarget!.CustomFont);
                _chooserTarget.CustomFont = spec with { SizePx = FontManager.AtlasBakedSize };
                _chooserTarget.FontSize = Math.Clamp(spec.SizePx, 8f, 72f);
                changed = true;
            }
            _fontChooser = null;
            _chooserTarget = null;
        }

        if (!ImGui.BeginTabBar("PrettyFlyTabs")) return;

        // ── General ──────────────────────────────────────────────────────────
        if (ImGui.BeginTabItem("General"))
        {
            ImGui.Spacing();

            var enabled = _config.Enabled;
            if (ImGui.Checkbox("Enabled", ref enabled)) { _config.Enabled = enabled; changed = true; }

            var suppress = _config.SuppressNative;
            if (ImGui.Checkbox("Suppress Native FlyText", ref suppress)) { _config.SuppressNative = suppress; changed = true; }

            var truncate = _config.TruncateLargeNumbers;
            if (ImGui.Checkbox("Truncate Large Numbers (10k+)", ref truncate)) { _config.TruncateLargeNumbers = truncate; changed = true; }

            ImGui.Spacing();
            ImGui.Separator();
            ImGui.Spacing();

            var quiet = _config.QuietMode;
            if (ImGui.Checkbox("Quiet Mode (immune hits only)", ref quiet)) { _config.QuietMode = quiet; changed = true; }

            ImGui.Spacing();
            ImGui.Separator();
            ImGui.Spacing();

            var yOffset = _config.NameplateYOffset;
            ImGui.SetNextItemWidth(150);
            if (ImGui.DragFloat("FlyText Y Offset", ref yOffset, 0.5f, -200f, 200f, "%.0f px"))
            {
                _config.NameplateYOffset = yOffset;
                changed = true;
            }

            ImGui.Spacing();
            ImGui.Separator();
            ImGui.Spacing();

            var lifetime = _config.EntryLifetime;
            ImGui.SetNextItemWidth(150);
            if (ImGui.DragFloat("FlyText Lifespan", ref lifetime, 0.05f, 0.5f, 10f, "%.1f s"))
            {
                _config.EntryLifetime = lifetime;
                changed = true;
            }

            var floatSpeed = _config.FloatSpeed;
            ImGui.SetNextItemWidth(150);
            if (ImGui.DragFloat("Float Speed (default)", ref floatSpeed, 1f, 0f, 500f, "%.0f px/s"))
            {
                _config.FloatSpeed = floatSpeed;
                changed = true;
            }

            ImGui.Spacing();
            ImGui.Separator();
            ImGui.Spacing();

            ImGui.TextDisabled("Zone Editor");
            ImGui.SameLine();
            var editing = _zoneOverlay.IsOpen;
            if (editing) ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.6f, 0.2f, 0.2f, 1f));
            if (ImGui.SmallButton(editing ? "Stop Editing" : "Edit on Screen"))
                _zoneOverlay.IsOpen = !_zoneOverlay.IsOpen;
            if (editing) ImGui.PopStyleColor();
            ImGui.SameLine();
            if (ImGui.SmallButton("Test")) _flyTextManager.SpawnTest();

            ImGui.Spacing();
            ImGui.Separator();
            ImGui.Spacing();

            if (ImGui.CollapsingHeader("Damage Colors"))
            {
                ImGui.Spacing();
                ImGui.TextDisabled("Used when Color Mode is 'By Attack Type' on a type tab.");
                ImGui.Spacing();

                ImGui.TextUnformatted("Attack Type");
                ImGui.Indent();
                var cPhys = UintToVec4(_config.AttackTypeColorPhysical);
                if (ImGui.ColorEdit4("Physical",          ref cPhys))  { _config.AttackTypeColorPhysical = Vec4ToUint(cPhys);  changed = true; }
                var cMagic = UintToVec4(_config.AttackTypeColorMagic);
                if (ImGui.ColorEdit4("Magic (unaspected)", ref cMagic)) { _config.AttackTypeColorMagic    = Vec4ToUint(cMagic); changed = true; }
                var cDark = UintToVec4(_config.AttackTypeColorDarkness);
                if (ImGui.ColorEdit4("Darkness",           ref cDark))  { _config.AttackTypeColorDarkness = Vec4ToUint(cDark);  changed = true; }
                ImGui.Unindent();

                ImGui.Spacing();
                ImGui.TextUnformatted("Element (overrides Attack Type)");
                ImGui.Indent();
                var cFire  = UintToVec4(_config.ElementColorFire);
                if (ImGui.ColorEdit4("Fire",    ref cFire))    { _config.ElementColorFire    = Vec4ToUint(cFire);    changed = true; }
                var cIce   = UintToVec4(_config.ElementColorIce);
                if (ImGui.ColorEdit4("Ice",     ref cIce))     { _config.ElementColorIce     = Vec4ToUint(cIce);     changed = true; }
                var cWind  = UintToVec4(_config.ElementColorWind);
                if (ImGui.ColorEdit4("Wind",    ref cWind))    { _config.ElementColorWind    = Vec4ToUint(cWind);    changed = true; }
                var cEarth = UintToVec4(_config.ElementColorEarth);
                if (ImGui.ColorEdit4("Earth",   ref cEarth))   { _config.ElementColorEarth   = Vec4ToUint(cEarth);   changed = true; }
                var cThund = UintToVec4(_config.ElementColorThunder);
                if (ImGui.ColorEdit4("Thunder", ref cThund))   { _config.ElementColorThunder = Vec4ToUint(cThund);   changed = true; }
                var cWater = UintToVec4(_config.ElementColorWater);
                if (ImGui.ColorEdit4("Water",   ref cWater))   { _config.ElementColorWater   = Vec4ToUint(cWater);   changed = true; }
                var cHoly  = UintToVec4(_config.ElementColorHoly);
                if (ImGui.ColorEdit4("Holy",    ref cHoly))    { _config.ElementColorHoly    = Vec4ToUint(cHoly);    changed = true; }
                ImGui.Unindent();
            }

            ImGui.EndTabItem();
        }

        if (ImGui.BeginTabItem("Auto-Attacks"))
        {
            ImGui.Spacing();
            changed |= DrawTypeConfig(_config.AutoAttackConfig, showIcon: false);
            ImGui.EndTabItem();
        }

        if (ImGui.BeginTabItem("Abilities"))
        {
            ImGui.Spacing();
            changed |= DrawTypeConfig(_config.AbilityConfig);
            ImGui.EndTabItem();
        }

        if (ImGui.BeginTabItem("DoTs"))
        {
            ImGui.Spacing();
            changed |= DrawTypeConfig(_config.DoTConfig);
            ImGui.EndTabItem();
        }

        if (ImGui.BeginTabItem("Heals"))
        {
            ImGui.Spacing();
            var attachHeal = _config.AttachIncomingHealToNameplate;
            if (ImGui.Checkbox("Attach to Player Nameplate", ref attachHeal))
            {
                _config.AttachIncomingHealToNameplate = attachHeal;
                changed = true;
            }
            if (!_config.AttachIncomingHealToNameplate)
            {
                ImGui.Spacing();
                ImGui.TextDisabled("Heal Zone");
                changed |= DrawZone(_config.IncomingHealZone);
            }
            if (_config.AttachIncomingHealToNameplate)
            {
                ImGui.Spacing();
                ImGui.Separator();
                ImGui.Spacing();
                changed |= DrawTypeConfig(_config.IncomingHealConfig);
            }
            ImGui.EndTabItem();
        }

        if (ImGui.BeginTabItem("HoTs"))
        {
            ImGui.Spacing();
            changed |= DrawTypeConfig(_config.HoTConfig);
            ImGui.EndTabItem();
        }

        if (ImGui.BeginTabItem("Incoming Damage"))
        {
            ImGui.Spacing();
            changed |= DrawTypeConfig(_config.IncomingDamageConfig);
            ImGui.Spacing();
            ImGui.TextDisabled("Zone");
            changed |= DrawZone(_config.IncomingDamageZone);
            ImGui.EndTabItem();
        }

        if (ImGui.BeginTabItem("Buffs / Debuffs"))
        {
            ImGui.Spacing();
            if (ImGui.CollapsingHeader("Buffs"))
            {
                ImGui.Spacing();
                ImGui.PushID("buff");
                changed |= DrawTypeConfig(_config.BuffConfig, showColorMode: false, showCritOptions: false, showFadingOption: true);
                ImGui.PopID();
            }

            ImGui.Spacing();
            if (ImGui.CollapsingHeader("Debuffs"))
            {
                ImGui.Spacing();
                ImGui.PushID("debuff");
                changed |= DrawTypeConfig(_config.DebuffConfig, showColorMode: false, showCritOptions: false, showFadingOption: true);
                ImGui.PopID();
            }

            ImGui.Spacing();
            ImGui.TextDisabled("Zone");
            changed |= DrawZone(_config.IncomingBuffDebuffZone);
            ImGui.EndTabItem();
        }

        ImGui.EndTabBar();

        if (changed)
            _config.Save(_pluginInterface);
    }

    private bool DrawTypeConfig(FlyTextTypeConfig cfg, bool showIcon = true, bool showColorMode = true, bool showCritOptions = true, bool showFadingOption = false)
    {
        var changed = false;

        var hidden = cfg.Hidden;
        if (ImGui.Checkbox("Hide", ref hidden)) { cfg.Hidden = hidden; changed = true; }

        if (showFadingOption)
        {
            var hideFading = cfg.HideFading;
            if (ImGui.Checkbox("Hide Fading Message", ref hideFading)) { cfg.HideFading = hideFading; changed = true; }
        }

        ImGui.Spacing();

        ImGui.BeginDisabled(cfg.Hidden);

        ImGui.Separator();
        ImGui.TextDisabled("Display");
        ImGui.Spacing();

        ImGui.TextUnformatted("Font:");
        ImGui.SameLine();
        ImGui.TextDisabled(cfg.CustomFont != null ? FontFamilyName(cfg.CustomFont) : "Miedinger (Default)");
        ImGui.SameLine();
        if (ImGui.SmallButton("Choose..."))
        {
            _fontChooser = SingleFontChooserDialog.CreateAuto(_uiBuilder);
            if (cfg.CustomFont != null)
                _fontChooser.SelectedFont = cfg.CustomFont with { SizePx = cfg.FontSize };
            _chooserTarget = cfg;
        }
        if (cfg.CustomFont != null)
        {
            ImGui.SameLine();
            if (ImGui.SmallButton("Reset"))
            {
                _fontManager.ReleaseHandle(cfg.CustomFont);
                cfg.CustomFont = null;
                changed = true;
            }
        }

        var fontSize = cfg.FontSize;
        ImGui.SetNextItemWidth(150);
        if (ImGui.DragFloat("Font Size", ref fontSize, 0.5f, 8f, 72f, "%.0f px")) { cfg.FontSize = fontSize; changed = true; }

        if (showColorMode)
        {
            var colorMode = (int)cfg.ColorMode;
            ImGui.SetNextItemWidth(150);
            if (ImGui.Combo("Color Mode", ref colorMode, "Custom\0By Attack Type\0")) { cfg.ColorMode = (ColorMode)colorMode; changed = true; }
        }

        if (!showColorMode || cfg.ColorMode == ColorMode.Custom)
        {
            var color = UintToVec4(cfg.Color);
            if (ImGui.ColorEdit4("Color", ref color)) { cfg.Color = Vec4ToUint(color); changed = true; }
        }

        ImGui.Spacing();
        ImGui.Separator();
        ImGui.TextDisabled("Customization");
        ImGui.Spacing();

        var animType = (int)cfg.AnimationType;
        ImGui.SetNextItemWidth(150);
        if (ImGui.Combo("Animation", ref animType, "Vertical\0Fountain\0Float\0"))
        {
            cfg.AnimationType = (AnimationType)animType;
            changed = true;
        }

        if (cfg.AnimationType == AnimationType.Fountain)
        {
            ImGui.Indent();
            var fSpread = cfg.FountainSpread;
            ImGui.SetNextItemWidth(150);
            if (ImGui.DragFloat("Fountain Width", ref fSpread, 1f, 0f, 500f, "%.0f px/s")) { cfg.FountainSpread = fSpread; changed = true; }
            ImGui.Unindent();
        }

        ImGui.Spacing();

        if (showIcon)
        {
            var icon = cfg.ShowIcon;
            if (ImGui.Checkbox("Show Icon", ref icon)) { cfg.ShowIcon = icon; changed = true; }
        }

        if (showCritOptions)
        {
            var crits = cfg.MakeCritsBigger;
            if (ImGui.Checkbox("Emphasize Crits", ref crits)) { cfg.MakeCritsBigger = crits; changed = true; }
            if (cfg.MakeCritsBigger)
            {
                ImGui.Indent();
                var scale = cfg.CritScale;
                ImGui.SetNextItemWidth(150);
                if (ImGui.DragFloat("Scale", ref scale, 0.05f, 1.0f, 3.0f, "%.2fx")) { cfg.CritScale = scale; changed = true; }
                ImGui.Unindent();
            }
        }

        var overrideSpeed = cfg.OverrideFloatSpeed;
        if (ImGui.Checkbox("Speed Override", ref overrideSpeed)) { cfg.OverrideFloatSpeed = overrideSpeed; changed = true; }
        if (cfg.OverrideFloatSpeed)
        {
            ImGui.Indent();
            var speed = cfg.FloatSpeed;
            ImGui.SetNextItemWidth(150);
            if (ImGui.DragFloat("Float Speed", ref speed, 1f, 0f, 500f, "%.0f px/s")) { cfg.FloatSpeed = speed; changed = true; }
            ImGui.Unindent();
        }

        ImGui.EndDisabled();

        return changed;
    }

    private static string FontFamilyName(SingleFontSpec spec)
    {
        var s = spec.FontId.ToString() ?? string.Empty;
        var i = s.LastIndexOf(':');
        return i >= 0 ? s[(i + 1)..] : s;
    }

    private static Vector4 UintToVec4(uint c) => new(
        (c & 0xFF) / 255f,
        ((c >> 8) & 0xFF) / 255f,
        ((c >> 16) & 0xFF) / 255f,
        ((c >> 24) & 0xFF) / 255f);

    private static uint Vec4ToUint(Vector4 v) =>
        ((uint)(v.W * 255f) << 24) |
        ((uint)(v.Z * 255f) << 16) |
        ((uint)(v.Y * 255f) << 8) |
        (uint)(v.X * 255f);

    private static bool DrawZone(FlyTextZone zone)
    {
        var changed = false;
        var x = zone.X;
        var y = zone.Y;

        ImGui.SetNextItemWidth(120);
        if (ImGui.DragFloat("X##zone", ref x, 1f, 0f, 9999f, "%.0f")) { zone.X = x; changed = true; }
        ImGui.SameLine();
        ImGui.SetNextItemWidth(120);
        if (ImGui.DragFloat("Y##zone", ref y, 1f, 0f, 9999f, "%.0f")) { zone.Y = y; changed = true; }

        return changed;
    }
}
