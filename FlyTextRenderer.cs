using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures;
using Dalamud.Plugin.Services;
using PrettyFly.Configuration;
using PrettyFly.GameInterop;

namespace PrettyFly;

public class FlyTextRenderer(FlyTextManager manager, Configuration.Configuration config,
    IGameGui gameGui, FontManager fontManager, ITextureProvider textureProvider)
{
    private readonly Dictionary<uint, ISharedImmediateTexture> _iconCache = new();

    public void Draw()
    {
        if (!config.Enabled) return;

        var drawList = ImGui.GetForegroundDrawList();
        var bakedSize = FontManager.AtlasBakedSize;

        foreach (var entry in manager.Entries)
        {
            var anchor = ResolveAnchor(entry);
            if (anchor is null) continue;

            var typeConfig = ResolveTypeConfig(entry);
            var fontHandle = fontManager.GetHandle(typeConfig?.CustomFont);
            if (!fontHandle.Available) continue;

            using (fontHandle.Push())
            {
                var font = ImGui.GetFont();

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
                    case AnimationType.Float:
                    {
                        var t = entry.Age;
                        var peak = typeConfig?.CritScale ?? 1.5f;
                        var scaleMult = peak - (peak - 0.3f) * MathF.Exp(-t * 10f);
                        effectiveFontSize *= scaleMult;
                        animatedPos = new Vector2(
                            anchor.Value.X + entry.SpawnOffsetX + entry.VelocityX * t,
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

                var byteAlpha = (uint) (entry.Alpha * 255f);
                var textColor = WithAlpha(entry.Color, byteAlpha);
                var outlineColor = WithAlpha(FlyTextColor.ToImCol32(FlyTextColor.Black), (uint) (byteAlpha * 0.5f));

                var scale = effectiveFontSize / bakedSize;
                if (entry.TextSize == Vector2.Zero)
                    entry.TextSize = ImGui.CalcTextSize(entry.Text);
                var centeredPos = animatedPos - new Vector2(entry.TextSize.X * scale / 2f, 0f);

                // Drop shadow
                drawList.AddText(font, effectiveFontSize, centeredPos + new Vector2(2, 2), outlineColor, entry.Text);

                // 1px border (8 surrounding offsets)
                for (var ox = -1; ox <= 1; ox++)
                for (var oy = -1; oy <= 1; oy++)
                {
                    if (ox == 0 && oy == 0) continue;
                    drawList.AddText(font, effectiveFontSize, centeredPos + new Vector2(ox, oy), outlineColor,
                        entry.Text);
                }

                // Main text
                drawList.AddText(font, effectiveFontSize, centeredPos, textColor, entry.Text);

                // Action icon (optional, per type config)
                if (typeConfig?.ShowIcon != true || entry.IconId == 0) continue;
                var iconSize = new Vector2(effectiveFontSize);
                var iconPos = centeredPos - new Vector2(iconSize.X + 4f, 0f);
                if (!_iconCache.TryGetValue(entry.IconId, out var iconTex))
                {
                    iconTex = textureProvider.GetFromGameIcon(new GameIconLookup(entry.IconId));
                    _iconCache[entry.IconId] = iconTex;
                }

                var wrap = iconTex.GetWrapOrEmpty();
                drawList.AddImage(wrap.Handle, iconPos, iconPos + iconSize,
                    Vector2.Zero, Vector2.One, WithAlpha(FlyTextColor.ToImCol32(FlyTextColor.White), byteAlpha));
            }
        }
    }

    private FlyTextTypeConfig? ResolveTypeConfig(FlyTextEntry entry)
    {
        return entry.FlyTextType switch
        {
            FlyTextType.DoT => config.DoTConfig,
            FlyTextType.AutoAttack => config.AutoAttackConfig,
            FlyTextType.Ability => config.AbilityConfig,
            FlyTextType.HoT => config.HoTConfig,
            FlyTextType.IncomingHeal => config.IncomingHealConfig,
            FlyTextType.IncomingDamage => config.IncomingDamageConfig,
            FlyTextType.Buff => config.BuffConfig,
            FlyTextType.Debuff => config.DebuffConfig,
            _ => null
        };
    }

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
            FlyTextCategory.IncomingDamage => config.IncomingDamageZone,
            FlyTextCategory.IncomingHeal => config.IncomingHealZone,
            FlyTextCategory.IncomingBuffDebuff => config.IncomingBuffDebuffZone,
            _ => null
        };

        return zone?.Position;
    }

    private static uint WithAlpha(uint color, uint alpha)
    {
        return (color & 0x00FFFFFF) | (alpha << 24);
    }
}