using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures;
using Dalamud.Plugin.Services;
using PrettyFly.Configuration;
using PrettyFly.GameInterop;

namespace PrettyFly;

public class FlyTextRenderer( FlyTextManager manager, Configuration.Configuration config,
    IGameGui gameGui, FontManager fontManager, ITextureProvider textureProvider)
{
    public void Draw()
    {
        if (!config.Enabled) return;
        if (!fontManager.Ready) return;

        var drawList = ImGui.GetForegroundDrawList();
        var bakedSize = FontManager.AtlasBakedSize;

        using (fontManager.Push())
        {
            var font = ImGui.GetFont();

            foreach (var entry in manager.Entries)
            {
                var anchor = ResolveAnchor(entry);
                if (anchor is null) continue;

                var typeConfig = ResolveTypeConfig(entry);
                var floatSpeed = typeConfig?.OverrideFloatSpeed == true ? typeConfig.FloatSpeed : config.FloatSpeed;
                var baseSize = typeConfig?.FontSize ?? 24f;
                var effectiveFontSize = typeConfig?.MakeCritsBigger == true && entry.IsCrit
                    ? baseSize * typeConfig.CritScale
                    : baseSize;

                Vector2 animatedPos;
                switch (entry.AnimationType)
                {
                    case AnimationType.Fountain when typeConfig != null:
                    {
                        var t = entry.Age;
                        animatedPos = new Vector2(
                            anchor.Value.X + entry.SpawnOffsetX + entry.VelocityX * t,
                            anchor.Value.Y - floatSpeed * 1.5f * t + 0.5f * 80f * t * t);
                        break;
                    }
                    case AnimationType.Bam:
                    {
                        var t = entry.Age;
                        // Rapid ease-out scale punch: starts at 0.3x, asymptotes to peak quickly
                        var bamPeak = typeConfig?.BamPeakScale ?? 1.5f;
                        var bamScaleMult = bamPeak - (bamPeak - 0.3f) * MathF.Exp(-t * 10f);
                        effectiveFontSize *= bamScaleMult;
                        // Slow upward drift — the scale is the hero, not movement
                        animatedPos = new Vector2(
                            anchor.Value.X + entry.SpawnOffsetX,
                            anchor.Value.Y - t * floatSpeed * 0.35f);
                        break;
                    }
                    case AnimationType.Vertical:
                    default:
                        animatedPos = new Vector2(
                            anchor.Value.X + entry.SpawnOffsetX,
                            anchor.Value.Y - entry.Age * floatSpeed);
                        break;
                }

                var byteAlpha = (uint)(entry.Alpha * 255f);
                var textColor   = WithAlpha(entry.Color,    byteAlpha);
                var borderColor = WithAlpha(0xFF000000,     (uint)(byteAlpha * 0.5f));
                var shadowColor = WithAlpha(0xFF000000,     (uint)(byteAlpha * 0.5f));

                var scale = effectiveFontSize / bakedSize;
                var textSize = ImGui.CalcTextSize(entry.Text);
                var centeredPos = animatedPos - new Vector2(textSize.X * scale / 2f, 0f);

                // Drop shadow
                drawList.AddText(font, effectiveFontSize, centeredPos + new Vector2(2, 2), shadowColor, entry.Text);

                // 1px border (8 surrounding offsets)
                for (var ox = -1; ox <= 1; ox++)
                for (var oy = -1; oy <= 1; oy++)
                {
                    if (ox == 0 && oy == 0) continue;
                    drawList.AddText(font, effectiveFontSize, centeredPos + new Vector2(ox, oy), borderColor, entry.Text);
                }

                // Main text
                drawList.AddText(font, effectiveFontSize, centeredPos, textColor, entry.Text);

                // Action icon (optional, per type config)
                if (typeConfig?.ShowIcon != true || entry.IconId == 0) continue;
                var iconSize = new Vector2(effectiveFontSize);
                var iconPos = centeredPos - new Vector2(iconSize.X + 4f, 0f);
                var iconTex = textureProvider.GetFromGameIcon(new GameIconLookup(entry.IconId));
                var wrap = iconTex.GetWrapOrEmpty();
                drawList.AddImage(wrap.Handle, iconPos, iconPos + iconSize,
                    Vector2.Zero, Vector2.One, WithAlpha(0xFFFFFFFF, byteAlpha));
            }
        }
    }

    private FlyTextTypeConfig? ResolveTypeConfig(FlyTextEntry entry) => entry.FlyTextType switch
    {
        FlyTextType.DoT          => config.DoTConfig,
        FlyTextType.AutoAttack   => config.AutoAttackConfig,
        FlyTextType.Ability      => config.AbilityConfig,
        FlyTextType.HoT          => config.HoTConfig,
        FlyTextType.IncomingHeal => config.IncomingHealConfig,
        _                        => null
    };

    private Vector2? ResolveAnchor(FlyTextEntry entry)
    {
        switch (entry.Category)
        {
            case FlyTextCategory.OutgoingDamage or FlyTextCategory.OutgoingHeal when entry.ObjectAddress == nint.Zero:
                return config.IncomingDamageZone.Position;
            // No target at tick time — fall back to the incoming damage zone so it's still visible.
            case FlyTextCategory.OutgoingDamage or FlyTextCategory.OutgoingHeal:
            {
                var worldPos = MemoryHelpers.GetNamePlateWorldPosition(entry.ObjectAddress);
                if (worldPos is null || !gameGui.WorldToScreen(worldPos.Value, out var screenPos))
                    return config.IncomingDamageZone.Position;
                screenPos.Y += config.NameplateYOffset;
                return screenPos;
            }
            case FlyTextCategory.IncomingHeal
                when config.AttachIncomingHealToNameplate
                     && entry.ObjectAddress != nint.Zero:
            {
                var worldPos = MemoryHelpers.GetNamePlateWorldPosition(entry.ObjectAddress);
                if (worldPos is not null && gameGui.WorldToScreen(worldPos.Value, out var screenPos))
                {
                    screenPos.Y += config.NameplateYOffset;
                    return screenPos;
                }

                break;
            }
        }

        var zone = entry.Category switch
        {
            FlyTextCategory.IncomingDamage     => config.IncomingDamageZone,
            FlyTextCategory.IncomingHeal       => config.IncomingHealZone,
            FlyTextCategory.IncomingBuffDebuff => config.IncomingBuffDebuffZone,
            _ => null
        };

        return zone?.Position;
    }

    private static uint WithAlpha(uint color, uint alpha) =>
        (color & 0x00FFFFFF) | (alpha << 24);
}
