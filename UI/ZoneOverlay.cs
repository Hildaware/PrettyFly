using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;
using PrettyFly.Configuration;

namespace PrettyFly;

public class ZoneOverlay : Window
{
    private const float HandleWidth = 160f;
    private const float HandleHeight = 36f;

    private readonly Configuration.Configuration _config;
    private readonly IDalamudPluginInterface _pluginInterface;

    public ZoneOverlay(Configuration.Configuration config, IDalamudPluginInterface pluginInterface)
        : base("##PrettyFlyZoneOverlay",
            ImGuiWindowFlags.NoTitleBar |
            ImGuiWindowFlags.NoResize |
            ImGuiWindowFlags.NoScrollbar |
            ImGuiWindowFlags.NoScrollWithMouse |
            ImGuiWindowFlags.NoMove |
            ImGuiWindowFlags.NoBringToFrontOnFocus |
            ImGuiWindowFlags.NoFocusOnAppearing |
            ImGuiWindowFlags.NoNav |
            ImGuiWindowFlags.NoSavedSettings)
    {
        _config = config;
        _pluginInterface = pluginInterface;
        RespectCloseHotkey = false;
    }

    public override void PreDraw()
    {
        ImGui.SetNextWindowPos(Vector2.Zero);
        ImGui.SetNextWindowSize(ImGui.GetIO().DisplaySize);
        ImGui.SetNextWindowBgAlpha(0f);
    }

    public override void Draw()
    {
        var changed = false;

        changed |= DrawHandle("Incoming Damage", _config.IncomingDamageZone, Col(1.0f, 0.35f, 0.35f));
        changed |= DrawHandle("Incoming Heal", _config.IncomingHealZone, Col(0.35f, 1.0f, 0.35f));
        changed |= DrawHandle("Buffs / Debuffs", _config.IncomingBuffDebuffZone, Col(1.0f, 1.0f, 0.35f));

        var doneSize = new Vector2(110, 28);
        ImGui.SetCursorScreenPos(ImGui.GetIO().DisplaySize - doneSize - new Vector2(16, 16));
        if (ImGui.Button("Done Editing", doneSize))
            IsOpen = false;

        if (changed)
            _config.Save(_pluginInterface);
    }

    private static bool DrawHandle(string label, FlyTextZone zone, uint color)
    {
        var halfSize = new Vector2(HandleWidth / 2f, HandleHeight / 2f);
        var topLeft = zone.Position - halfSize;

        ImGui.SetCursorScreenPos(topLeft);
        ImGui.InvisibleButton($"##zone_{label}", new Vector2(HandleWidth, HandleHeight));

        var isActive = ImGui.IsItemActive();
        var isHovered = ImGui.IsItemHovered();
        var changed = false;

        if (isActive)
        {
            var delta = ImGui.GetIO().MouseDelta;
            zone.X += delta.X;
            zone.Y += delta.Y;
            changed = true;
        }

        var drawList = ImGui.GetWindowDrawList();
        var bgAlpha = isActive ? 0.85f : isHovered ? 0.65f : 0.45f;
        var bgColor = WithAlpha(color, (uint) (bgAlpha * 255));
        var borderColor = WithAlpha(color, 230);

        drawList.AddRectFilled(topLeft, topLeft + new Vector2(HandleWidth, HandleHeight), bgColor, 4f);
        drawList.AddRect(topLeft, topLeft + new Vector2(HandleWidth, HandleHeight), borderColor, 4f, 0, 1.5f);

        // Centre the label inside the handle
        var textSize = ImGui.CalcTextSize(label);
        var textPos = zone.Position - textSize / 2f;
        drawList.AddText(textPos + new Vector2(1, 1), FlyTextColor.ToImCol32(FlyTextColor.Black, 0x99), label);
        drawList.AddText(textPos, FlyTextColor.ToImCol32(FlyTextColor.White), label);

        if (isHovered || isActive)
            ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeAll);

        return changed;
    }

    private static uint Col(float r, float g, float b)
    {
        return 0xFF000000 |
               ((uint) (b * 255) << 16) |
               ((uint) (g * 255) << 8) |
               (uint) (r * 255);
    }

    private static uint WithAlpha(uint color, uint alpha)
    {
        return (color & 0x00FFFFFF) | (alpha << 24);
    }
}